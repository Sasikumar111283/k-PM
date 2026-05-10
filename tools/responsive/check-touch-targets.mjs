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

const MIN_TOUCH_SIZE_PX = 44
const BREAKPOINTS = [320, 768, 1024]
const VIEWPORT_HEIGHT = 900

const ROUTE_MAP = [
  { id: 'SCR-001', route: '/register', role: 'public' },
  { id: 'SCR-003', route: '/login', role: 'public' },
  { id: 'SCR-005', route: '/patient/appointments/slots', role: 'Patient' },
  { id: 'SCR-008', route: '/patient/intake/sample-appointment', role: 'Patient' },
  { id: 'SCR-009', route: '/patient/intake/sample-appointment/manual', role: 'Patient' },
  { id: 'SCR-010', route: '/documents/upload', role: 'Patient' },
  { id: 'SCR-013', route: '/staff/dashboard', role: 'Staff' },
  { id: 'SCR-014', route: '/staff/walkin-booking', role: 'Staff' },
  { id: 'SCR-015', route: '/staff/queue', role: 'Staff' },
  { id: 'SCR-016', route: '/staff/appointments/sample-appointment', role: 'Staff' },
  { id: 'SCR-018', route: '/staff/patients/sample-patient/code-verification', role: 'Staff' },
  { id: 'SCR-022', route: '/admin/audit-log', role: 'Admin' },
]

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

async function evaluateTouchTargets(page) {
  const selector = [
    'button',
    '[role="button"]',
    'input[type="button"]',
    'input[type="submit"]',
    'input[type="reset"]',
    'input[type="file"]',
    'select',
    'textarea',
    'a.touch-target',
    '.touch-target',
  ].join(', ')

  return page.evaluate(
    ({ interactiveSelector, minSizePx }) => {
      const candidates = Array.from(document.querySelectorAll(interactiveSelector))
      const failures = []

      for (const element of candidates) {
        const style = window.getComputedStyle(element)

        if (style.display === 'none' || style.visibility === 'hidden' || style.pointerEvents === 'none') {
          continue
        }

        if (element.hasAttribute('disabled') || element.getAttribute('aria-disabled') === 'true') {
          continue
        }

        if (element.getAttribute('data-touch-target-exempt') === 'true') {
          continue
        }

        const tag = element.tagName.toLowerCase()
        const inputType = tag === 'input' ? (element.getAttribute('type') || '').toLowerCase() : ''

        if (inputType === 'checkbox' || inputType === 'radio') {
          continue
        }

        const rect = element.getBoundingClientRect()
        if (rect.width <= 0 || rect.height <= 0) {
          continue
        }

        const width = Number(rect.width.toFixed(2))
        const height = Number(rect.height.toFixed(2))

        if (width >= minSizePx && height >= minSizePx) {
          continue
        }

        failures.push({
          tag,
          inputType,
          id: element.id || '',
          className: typeof element.className === 'string' ? element.className : '',
          role: element.getAttribute('role') || '',
          text: (element.textContent || '').trim().slice(0, 80),
          width,
          height,
        })
      }

      return {
        scannedCount: candidates.length,
        failureCount: failures.length,
        failures: failures.slice(0, 50),
      }
    },
    { interactiveSelector: selector, minSizePx: minSizePx },
  )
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
        for (const screen of ROUTE_MAP) {
          const context = contexts[screen.role]
          const page = await context.newPage()
          const targetUrl = `${BASE_URL}${screen.route}`

          try {
            await page.goto(targetUrl, { waitUntil: 'domcontentloaded', timeout: 45000 })

            try {
              await page.waitForLoadState('networkidle', { timeout: 10000 })
            } catch {
              // Some pages keep polling.
            }

            const measurement = await evaluateTouchTargets(page)
            const result = {
              screenId: screen.id,
              route: screen.route,
              role: screen.role,
              breakpoint,
              loadedUrl: page.url(),
              scannedCount: measurement.scannedCount,
              failureCount: measurement.failureCount,
              failures: measurement.failures,
              blocking: measurement.failureCount > 0,
            }

            results.push(result)
            console.log(
              `${screen.id} ${screen.route} @${breakpoint}px scanned=${result.scannedCount} failures=${result.failureCount}`,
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
    minimumTargetSizePx: MIN_TOUCH_SIZE_PX,
    breakpoints: BREAKPOINTS,
    totals: {
      checks: results.length,
      withViolations: blockingResults.length,
      violatingElements: results.reduce((sum, result) => sum + result.failureCount, 0),
    },
    results,
  }

  fs.mkdirSync(OUTPUT_DIR, { recursive: true })
  const reportPath = path.join(OUTPUT_DIR, 'touch-target-report.json')
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2), 'utf8')

  console.log(`Wrote touch target report: ${reportPath}`)

  if (blockingResults.length > 0) {
    console.error(
      `Touch target gate failed: ${blockingResults.length} check(s) reported controls smaller than ${MIN_TOUCH_SIZE_PX}px.`,
    )
    process.exit(1)
  }

  console.log('Touch target audit passed.')
}

run().catch((error) => {
  console.error('Touch target audit failed with an execution error.')
  console.error(error)
  process.exit(1)
})
