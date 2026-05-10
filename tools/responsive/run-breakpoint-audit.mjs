import fs from 'node:fs'
import path from 'node:path'
import process from 'node:process'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'

const currentDir = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(currentDir, '..', '..')
const requireFromApp = createRequire(path.join(repoRoot, 'app', 'package.json'))

const { chromium } = requireFromApp('playwright')

const BASE_URL = process.env.RESPONSIVE_BASE_URL || 'http://127.0.0.1:4173'
const OUTPUT_DIR = process.env.RESPONSIVE_OUTPUT_DIR || path.join(repoRoot, 'artifacts', 'responsive')

const BREAKPOINTS = [320, 768, 1024]
const VIEWPORT_HEIGHT = 900
const OVERFLOW_TOLERANCE_PX = 1

const SCREEN_MAP = [
  { id: 'SCR-001', route: '/register', role: 'public' },
  { id: 'SCR-003', route: '/login', role: 'public' },
  { id: 'SCR-005', route: '/patient/appointments/slots', role: 'Patient' },
  { id: 'SCR-006', route: '/patient/appointments/confirm', role: 'Patient' },
  { id: 'SCR-007', route: '/patient/appointments', role: 'Patient' },
  { id: 'SCR-008', route: '/patient/intake/sample-appointment', role: 'Patient' },
  { id: 'SCR-009', route: '/patient/intake/sample-appointment/manual', role: 'Patient' },
  { id: 'SCR-010', route: '/documents/upload', role: 'Patient' },
  { id: 'SCR-012', route: '/patient/waitlist', role: 'Patient' },
  { id: 'SCR-013', route: '/staff/dashboard', role: 'Staff' },
  { id: 'SCR-014', route: '/staff/walkin-booking', role: 'Staff' },
  { id: 'SCR-015', route: '/staff/queue', role: 'Staff' },
  { id: 'SCR-016', route: '/staff/appointments/sample-appointment', role: 'Staff' },
  { id: 'SCR-018', route: '/staff/patients/sample-patient/code-verification', role: 'Staff' },
  { id: 'SCR-021', route: '/admin/reminder-configurations', role: 'Admin' },
  { id: 'SCR-022', route: '/admin/audit-log', role: 'Admin' },
]

const PATIENT_FLOW_CHECKS = {
  '/patient/appointments/slots': ['.slot-search-form', '.slot-search-form-group input'],
  '/patient/intake/sample-appointment': ['.ai-intake-page', '.ai-chat-input-bar'],
  '/patient/intake/sample-appointment/manual': ['.manual-intake-page', '.manual-intake-form'],
  '/documents/upload': ['.document-upload-page', '.document-upload-zone'],
}

const DENSE_TABLE_CARD_FALLBACK_CHECKS = {
  '/admin/audit-log': ['.audit-mobile-cards'],
  '/admin/reminder-configurations': ['.reminder-mobile-cards'],
}

const ROLE_SESSION = {
  Patient: {
    accessToken: 'responsive-patient-token',
    refreshToken: 'responsive-patient-refresh-token',
    role: 'Patient',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
  Staff: {
    accessToken: 'responsive-staff-token',
    refreshToken: 'responsive-staff-refresh-token',
    role: 'Staff',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
  Admin: {
    accessToken: 'responsive-admin-token',
    refreshToken: 'responsive-admin-refresh-token',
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

async function analyzePage(page, screen, breakpoint) {
  const targetUrl = `${BASE_URL}${screen.route}`
  await page.goto(targetUrl, { waitUntil: 'domcontentloaded', timeout: 45000 })

  try {
    await page.waitForLoadState('networkidle', { timeout: 10000 })
  } catch {
    // Some routes poll continuously; continue with stable DOM snapshot.
  }

  const metrics = await page.evaluate((tolerance) => {
    const root = document.documentElement
    const body = document.body
    const viewportWidth = window.innerWidth
    const scrollWidth = Math.max(root?.scrollWidth ?? 0, body?.scrollWidth ?? 0)
    const overflowPx = Math.max(0, scrollWidth - viewportWidth)

    const offenders = Array.from(document.querySelectorAll('*'))
      .map((element) => {
        const rect = element.getBoundingClientRect()
        const style = window.getComputedStyle(element)

        if (style.display === 'none' || style.visibility === 'hidden') {
          return null
        }

        if (rect.width <= 0 || rect.height <= 0) {
          return null
        }

        const exceedsRight = rect.right - viewportWidth > tolerance
        const exceedsLeft = rect.left < -tolerance
        if (!exceedsRight && !exceedsLeft) {
          return null
        }

        return {
          tag: element.tagName.toLowerCase(),
          className: typeof element.className === 'string' ? element.className : '',
          id: element.id || '',
          right: Number(rect.right.toFixed(2)),
          left: Number(rect.left.toFixed(2)),
          width: Number(rect.width.toFixed(2)),
        }
      })
      .filter(Boolean)
      .slice(0, 12)

    return {
      viewportWidth,
      scrollWidth,
      overflowPx,
      hasOverflow: overflowPx > tolerance,
      offenders,
    }
  }, OVERFLOW_TOLERANCE_PX)

  const patientSelectors = PATIENT_FLOW_CHECKS[screen.route]
  const patientFlowMissingSelectors = []

  if (breakpoint === 320 && Array.isArray(patientSelectors)) {
    for (const selector of patientSelectors) {
      const isPresent = (await page.locator(selector).count()) > 0
      if (!isPresent) {
        patientFlowMissingSelectors.push(selector)
      }
    }
  }

  const cardFallbackSelectors = DENSE_TABLE_CARD_FALLBACK_CHECKS[screen.route]
  const missingCardFallbackSelectors = []

  if (breakpoint === 320 && Array.isArray(cardFallbackSelectors)) {
    for (const selector of cardFallbackSelectors) {
      const isVisible = await page.locator(selector).first().isVisible().catch(() => false)
      if (!isVisible) {
        missingCardFallbackSelectors.push(selector)
      }
    }
  }

  return {
    screenId: screen.id,
    route: screen.route,
    role: screen.role,
    breakpoint,
    loadedUrl: page.url(),
    overflow: metrics,
    patientFlowMissingSelectors,
    missingCardFallbackSelectors,
    blocking:
      metrics.hasOverflow ||
      patientFlowMissingSelectors.length > 0 ||
      missingCardFallbackSelectors.length > 0,
  }
}

async function run() {
  const browser = await chromium.launch({ headless: true })
  const startedAtUtc = new Date().toISOString()
  const results = []

  try {
    for (const breakpoint of BREAKPOINTS) {
      const contexts = {
        public: await browser.newContext({ viewport: { width: breakpoint, height: VIEWPORT_HEIGHT } }),
        Patient: await browser.newContext({
          viewport: { width: breakpoint, height: VIEWPORT_HEIGHT },
          storageState: storageStateForRole('Patient'),
        }),
        Staff: await browser.newContext({
          viewport: { width: breakpoint, height: VIEWPORT_HEIGHT },
          storageState: storageStateForRole('Staff'),
        }),
        Admin: await browser.newContext({
          viewport: { width: breakpoint, height: VIEWPORT_HEIGHT },
          storageState: storageStateForRole('Admin'),
        }),
      }

      try {
        for (const screen of SCREEN_MAP) {
          const context = contexts[screen.role]
          const page = await context.newPage()

          try {
            const result = await analyzePage(page, screen, breakpoint)
            results.push(result)

            console.log(
              `${screen.id} ${screen.route} @${breakpoint}px overflow=${result.overflow.overflowPx.toFixed(2)} patientMissing=${result.patientFlowMissingSelectors.length} cardFallbackMissing=${result.missingCardFallbackSelectors.length}`,
            )
          } finally {
            await page.close()
          }
        }
      } finally {
        await Promise.all(Object.values(contexts).map((context) => context.close()))
      }
    }
  } finally {
    await browser.close()
  }

  const blockingResults = results.filter((result) => result.blocking)
  const report = {
    startedAtUtc,
    completedAtUtc: new Date().toISOString(),
    baseUrl: BASE_URL,
    breakpoints: BREAKPOINTS,
    totals: {
      checks: results.length,
      withBlockingIssues: blockingResults.length,
      overflowFailures: results.filter((result) => result.overflow.hasOverflow).length,
      patientFlowFailures: results.filter((result) => result.patientFlowMissingSelectors.length > 0).length,
      cardFallbackFailures: results.filter((result) => result.missingCardFallbackSelectors.length > 0).length,
    },
    results,
  }

  fs.mkdirSync(OUTPUT_DIR, { recursive: true })
  const reportPath = path.join(OUTPUT_DIR, 'breakpoint-audit-report.json')
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2), 'utf8')

  console.log(`Wrote responsive breakpoint report: ${reportPath}`)

  if (blockingResults.length > 0) {
    console.error(
      `Responsive breakpoint gate failed: ${blockingResults.length} check(s) reported overflow or missing responsive requirements.`,
    )
    process.exit(1)
  }

  console.log('Responsive breakpoint audit passed.')
}

run().catch((error) => {
  console.error('Responsive breakpoint audit failed with an execution error.')
  console.error(error)
  process.exit(1)
})
