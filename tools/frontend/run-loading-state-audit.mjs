import fs from 'node:fs'
import path from 'node:path'
import process from 'node:process'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'

const currentDir = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(currentDir, '..', '..')
const requireFromApp = createRequire(path.join(repoRoot, 'app', 'package.json'))
const { chromium } = requireFromApp('playwright')

const BASE_URL = process.env.FRONTEND_BASE_URL || 'http://127.0.0.1:4173'
const OUTPUT_DIR = process.env.FRONTEND_OUTPUT_DIR || path.join(repoRoot, 'artifacts', 'frontend-quality')
const OUTPUT_PATH = path.join(OUTPUT_DIR, 'loading-state-audit-report.json')

const SKELETON_APPEARANCE_DEADLINE_MS = 200
const MIN_SKELETON_VISIBLE_MS = 250
const DISAPPEAR_WAIT_TIMEOUT_MS = 2400
const POST_LOAD_WAIT_TIMEOUT_MS = 1200

const ROUTE_AUDITS = [
  {
    id: 'SCR-012',
    route: '/patient/waitlist',
    role: 'Patient',
    skeletonSelectors: ['[aria-label="Loading content"]', '.slot-skeleton-grid'],
    postLoadSelectors: ['.waitlist-entry-list', '.waitlist-empty-state', '.slot-banner-critical'],
    verifyFastResponseMinimum: true,
  },
  {
    id: 'SCR-004',
    route: '/patient/dashboard',
    role: 'Patient',
    skeletonSelectors: ['[aria-label="Loading content"]'],
    postLoadSelectors: ['.patient-dashboard-grid', '.patient-dashboard-empty', '.patient-dashboard-status-error'],
    verifyFastResponseMinimum: false,
  },
  {
    id: 'SCR-013',
    route: '/staff/dashboard',
    role: 'Staff',
    skeletonSelectors: ['[aria-label="Loading audit records"]', '.slot-skeleton-grid'],
    postLoadSelectors: ['.staff-appointments-table-wrapper', '.slot-empty-state', '.staff-refresh-indicator'],
    verifyFastResponseMinimum: false,
  },
  {
    id: 'SCR-015',
    route: '/staff/queue',
    role: 'Staff',
    skeletonSelectors: ['.slot-skeleton-grid'],
    postLoadSelectors: ['.same-day-queue-mobile-list', '.slot-empty-state', '[role="listbox"]'],
    verifyFastResponseMinimum: true,
  },
  {
    id: 'SCR-019',
    route: '/admin/dashboard',
    role: 'Admin',
    skeletonSelectors: ['[aria-label="Loading audit records"]'],
    postLoadSelectors: ['.admin-users-card', '.admin-empty-state', '.admin-alert'],
    verifyFastResponseMinimum: false,
  },
  {
    id: 'SCR-021',
    route: '/admin/reminder-configurations',
    role: 'Admin',
    skeletonSelectors: ['[aria-label="Loading audit records"]'],
    postLoadSelectors: ['.reminder-config-page', '.admin-alert', '.reminder-config-table'],
    verifyFastResponseMinimum: false,
  },
  {
    id: 'SCR-023',
    route: '/admin/ai-report',
    role: 'Admin',
    skeletonSelectors: ['[aria-label="Loading metrics"]', '.skeleton-table'],
    postLoadSelectors: ['.section-card', '.error-banner', '.no-sessions'],
    verifyFastResponseMinimum: false,
  },
  {
    id: 'SCR-018',
    route: '/staff/patients/sample-patient/code-verification',
    role: 'Staff',
    skeletonSelectors: ['[aria-label="Loading code suggestions"]'],
    postLoadSelectors: ['.cv-layout', '.cv-banner', '.cv-card-list'],
    verifyFastResponseMinimum: true,
  },
]

const ROLE_SESSION = {
  Patient: {
    accessToken: 'frontend-quality-patient-token',
    refreshToken: 'frontend-quality-patient-refresh-token',
    role: 'Patient',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
  Staff: {
    accessToken: 'frontend-quality-staff-token',
    refreshToken: 'frontend-quality-staff-refresh-token',
    role: 'Staff',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
  Admin: {
    accessToken: 'frontend-quality-admin-token',
    refreshToken: 'frontend-quality-admin-refresh-token',
    role: 'Admin',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
}

const ROLE_PROFILE = {
  Patient: { email: 'patient@local.test', firstName: 'Pat', lastName: 'Ient' },
  Staff: { email: 'staff@local.test', firstName: 'Sta', lastName: 'Ff' },
  Admin: { email: 'admin@local.test', firstName: 'Ad', lastName: 'Min' },
}

function storageStateForRole(role) {
  if (role === 'public') {
    return undefined
  }

  return {
    cookies: [],
    origins: [
      {
        origin: BASE_URL,
        localStorage: [
          {
            name: 'propeliq.auth.session.v1',
            value: JSON.stringify(ROLE_SESSION[role]),
          },
          {
            name: 'propeliq.profile.snapshot.v1',
            value: JSON.stringify(ROLE_PROFILE[role]),
          },
        ],
      },
    ],
  }
}

async function isAnySelectorVisible(page, selectors) {
  return page.evaluate((targetSelectors) => {
    for (const selector of targetSelectors) {
      const matches = document.querySelectorAll(selector)
      for (const node of matches) {
        const element = node
        const style = window.getComputedStyle(element)
        const rect = element.getBoundingClientRect()
        const visible =
          style.display !== 'none' &&
          style.visibility !== 'hidden' &&
          style.opacity !== '0' &&
          rect.width > 0 &&
          rect.height > 0

        if (visible) {
          return true
        }
      }
    }

    return false
  }, selectors)
}

async function waitForVisible(page, selectors, timeoutMs) {
  const started = Date.now()
  while (Date.now() - started <= timeoutMs) {
    if (await isAnySelectorVisible(page, selectors)) {
      return Date.now()
    }

    await page.waitForTimeout(25)
  }

  return null
}

async function waitForHidden(page, selectors, timeoutMs) {
  const started = Date.now()
  while (Date.now() - started <= timeoutMs) {
    const anyVisible = await isAnySelectorVisible(page, selectors)
    if (!anyVisible) {
      return Date.now()
    }

    await page.waitForTimeout(25)
  }

  return null
}

async function analyzeRoute(page, config) {
  const targetUrl = `${BASE_URL}${config.route}`
  const violations = []

  await page.goto(targetUrl, { waitUntil: 'domcontentloaded', timeout: 45000 })

  try {
    await page.waitForLoadState('networkidle', { timeout: 6000 })
  } catch {
    // Some screens keep polling; continue with deterministic selector checks.
  }

  const routeStartedAt = Date.now()
  const firstVisibleAt = await waitForVisible(page, config.skeletonSelectors, SKELETON_APPEARANCE_DEADLINE_MS)

  if (!firstVisibleAt) {
    violations.push('skeleton_not_visible_within_200ms')
  }

  let hiddenAt = null
  let visibleDurationMs = null

  if (firstVisibleAt) {
    hiddenAt = await waitForHidden(page, config.skeletonSelectors, DISAPPEAR_WAIT_TIMEOUT_MS)
    if (hiddenAt) {
      visibleDurationMs = hiddenAt - firstVisibleAt
    }

    if (config.verifyFastResponseMinimum) {
      if (!hiddenAt) {
        violations.push('skeleton_never_completed_in_fast_response_window')
      } else if (visibleDurationMs < MIN_SKELETON_VISIBLE_MS) {
        violations.push(`skeleton_minimum_display_violation_${visibleDurationMs}ms`)
      }
    }
  }

  const postLoadVisibleAt = await waitForVisible(page, config.postLoadSelectors, POST_LOAD_WAIT_TIMEOUT_MS)
  if (!postLoadVisibleAt) {
    violations.push('blank_panel_or_missing_post_load_content')
  }

  return {
    screenId: config.id,
    route: config.route,
    role: config.role,
    loadedUrl: page.url(),
    firstSkeletonVisibleAtMs: firstVisibleAt ? firstVisibleAt - routeStartedAt : null,
    skeletonVisibleDurationMs: visibleDurationMs,
    postLoadContentVisibleAtMs: postLoadVisibleAt ? postLoadVisibleAt - routeStartedAt : null,
    verifyFastResponseMinimum: config.verifyFastResponseMinimum,
    violations,
    blocking: violations.length > 0,
  }
}

async function run() {
  const browser = await chromium.launch({ headless: true })
  const startedAtUtc = new Date().toISOString()
  const results = []

  const contexts = {
    public: await browser.newContext(),
    Patient: await browser.newContext({ storageState: storageStateForRole('Patient') }),
    Staff: await browser.newContext({ storageState: storageStateForRole('Staff') }),
    Admin: await browser.newContext({ storageState: storageStateForRole('Admin') }),
  }

  try {
    for (const config of ROUTE_AUDITS) {
      const context = contexts[config.role]
      const page = await context.newPage()

      try {
        const result = await analyzeRoute(page, config)
        results.push(result)

        console.log(
          `${config.id} ${config.route} first=${result.firstSkeletonVisibleAtMs ?? 'none'}ms visible=${result.skeletonVisibleDurationMs ?? 'n/a'}ms postLoad=${result.postLoadContentVisibleAtMs ?? 'none'}ms violations=${result.violations.length}`,
        )
      } catch (error) {
        results.push({
          screenId: config.id,
          route: config.route,
          role: config.role,
          loadedUrl: `${BASE_URL}${config.route}`,
          firstSkeletonVisibleAtMs: null,
          skeletonVisibleDurationMs: null,
          postLoadContentVisibleAtMs: null,
          verifyFastResponseMinimum: config.verifyFastResponseMinimum,
          violations: [`execution_error:${error instanceof Error ? error.message : String(error)}`],
          blocking: true,
        })
      } finally {
        await page.close()
      }
    }
  } finally {
    await Promise.all(Object.values(contexts).map((context) => context.close()))
    await browser.close()
  }

  const blockingResults = results.filter((item) => item.blocking)
  const report = {
    startedAtUtc,
    completedAtUtc: new Date().toISOString(),
    baseUrl: BASE_URL,
    thresholds: {
      skeletonAppearanceDeadlineMs: SKELETON_APPEARANCE_DEADLINE_MS,
      minimumSkeletonVisibleMs: MIN_SKELETON_VISIBLE_MS,
    },
    totals: {
      checks: results.length,
      withBlockingIssues: blockingResults.length,
    },
    results,
  }

  fs.mkdirSync(OUTPUT_DIR, { recursive: true })
  fs.writeFileSync(OUTPUT_PATH, JSON.stringify(report, null, 2), 'utf8')

  console.log(`Wrote loading state report: ${OUTPUT_PATH}`)

  if (blockingResults.length > 0) {
    console.error(`Frontend loading-state gate failed: ${blockingResults.length} route check(s) reported blocking regressions.`)
    process.exit(1)
  }

  console.log('Frontend loading-state audit passed.')
}

run().catch((error) => {
  console.error('Frontend loading-state audit failed with an execution error.')
  console.error(error)
  process.exit(1)
})
