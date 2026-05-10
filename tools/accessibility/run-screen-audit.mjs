import fs from 'node:fs'
import path from 'node:path'
import process from 'node:process'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'

const currentDir = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(currentDir, '..', '..')
const requireFromApp = createRequire(path.join(repoRoot, 'app', 'package.json'))

const { chromium } = requireFromApp('playwright')
const axePlaywright = requireFromApp('@axe-core/playwright')
const AxeBuilder = axePlaywright.default ?? axePlaywright

const BASE_URL = process.env.A11Y_BASE_URL || 'http://127.0.0.1:4173'
const OUTPUT_DIR = process.env.A11Y_OUTPUT_DIR || path.join(repoRoot, 'artifacts', 'accessibility')

const SCREEN_MAP = [
  { id: 'SCR-001', route: '/register', role: 'public' },
  { id: 'SCR-002', route: '/verify-email', role: 'public' },
  { id: 'SCR-003', route: '/login', role: 'public' },
  { id: 'SCR-004', route: '/patient/dashboard', role: 'Patient' },
  { id: 'SCR-005', route: '/patient/appointments/slots', role: 'Patient' },
  { id: 'SCR-006', route: '/patient/appointments/confirm', role: 'Patient' },
  { id: 'SCR-007', route: '/patient/appointments', role: 'Patient' },
  { id: 'SCR-008', route: '/patient/intake/sample-appointment', role: 'Patient' },
  { id: 'SCR-009', route: '/patient/intake/sample-appointment/manual', role: 'Patient' },
  { id: 'SCR-010', route: '/documents/upload', role: 'Patient' },
  { id: 'SCR-011', route: '/patient/profile', role: 'Patient' },
  { id: 'SCR-012', route: '/patient/waitlist', role: 'Patient' },
  { id: 'SCR-013', route: '/staff/dashboard', role: 'Staff' },
  { id: 'SCR-014', route: '/staff/walkin-booking', role: 'Staff' },
  { id: 'SCR-015', route: '/staff/queue', role: 'Staff' },
  { id: 'SCR-016', route: '/staff/appointments/sample-appointment', role: 'Staff' },
  { id: 'SCR-017', route: '/staff/patients/sample-patient/360', role: 'Staff' },
  { id: 'SCR-018', route: '/staff/patients/sample-patient/code-verification', role: 'Staff' },
  { id: 'SCR-019', route: '/admin/dashboard', role: 'Admin' },
  { id: 'SCR-020', route: '/admin/users/new', role: 'Admin' },
  { id: 'SCR-021', route: '/admin/reminder-configurations', role: 'Admin' },
  { id: 'SCR-022', route: '/admin/audit-log', role: 'Admin' },
  { id: 'SCR-023', route: '/admin/ai-report', role: 'Admin' },
]

const ROLE_SESSION = {
  Patient: {
    accessToken: 'a11y-patient-token',
    refreshToken: 'a11y-patient-refresh-token',
    role: 'Patient',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
  Staff: {
    accessToken: 'a11y-staff-token',
    refreshToken: 'a11y-staff-refresh-token',
    role: 'Staff',
    expiresIn: 3600,
    accessTokenExpiresAtUtc: '2099-12-31T00:00:00.000Z',
  },
  Admin: {
    accessToken: 'a11y-admin-token',
    refreshToken: 'a11y-admin-refresh-token',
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

function hasWcagAaTag(violation) {
  return violation.tags.some((tag) => tag === 'wcag2aa' || tag === 'wcag21aa' || tag === 'wcag22aa')
}

function isFocusViolation(violation) {
  return violation.id.includes('focus')
}

async function analyzeScreen(context, screen) {
  const page = await context.newPage()

  const targetUrl = `${BASE_URL}${screen.route}`
  await page.goto(targetUrl, { waitUntil: 'domcontentloaded', timeout: 45000 })

  try {
    await page.waitForLoadState('networkidle', { timeout: 10000 })
  } catch {
    // Some routes continue polling; DOM is enough for deterministic axe scan.
  }

  const builder = new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'])
  const analysis = await builder.analyze()

  const criticalWcagViolations = analysis.violations.filter(
    (violation) => violation.impact === 'critical' && hasWcagAaTag(violation),
  )

  const focusRegressions = analysis.violations.filter(
    (violation) =>
      (violation.impact === 'critical' || violation.impact === 'serious') &&
      isFocusViolation(violation) &&
      hasWcagAaTag(violation),
  )

  const result = {
    screenId: screen.id,
    route: screen.route,
    role: screen.role,
    loadedUrl: page.url(),
    violationCount: analysis.violations.length,
    criticalWcagCount: criticalWcagViolations.length,
    focusRegressionCount: focusRegressions.length,
    blocking: criticalWcagViolations.length > 0 || focusRegressions.length > 0,
    blockingViolations: [...criticalWcagViolations, ...focusRegressions].map((violation) => ({
      id: violation.id,
      impact: violation.impact,
      help: violation.help,
      helpUrl: violation.helpUrl,
      nodeCount: violation.nodes.length,
      tags: violation.tags,
    })),
  }

  await page.close()
  return result
}

async function run() {
  const browser = await chromium.launch({ headless: true })
  const contexts = {
    public: await browser.newContext(),
    Patient: await browser.newContext({ storageState: storageStateForRole('Patient') }),
    Staff: await browser.newContext({ storageState: storageStateForRole('Staff') }),
    Admin: await browser.newContext({ storageState: storageStateForRole('Admin') }),
  }

  const startedAtUtc = new Date().toISOString()
  const results = []

  for (const screen of SCREEN_MAP) {
    const context = contexts[screen.role]
    const result = await analyzeScreen(context, screen)
    results.push(result)

    console.log(
      `${screen.id} ${screen.route} violations=${result.violationCount} critical=${result.criticalWcagCount} focus=${result.focusRegressionCount}`,
    )
  }

  await Promise.all(Object.values(contexts).map((context) => context.close()))
  await browser.close()

  const blockingScreens = results.filter((result) => result.blocking)

  const report = {
    startedAtUtc,
    completedAtUtc: new Date().toISOString(),
    baseUrl: BASE_URL,
    totals: {
      screens: SCREEN_MAP.length,
      withBlockingViolations: blockingScreens.length,
      blockingViolationCount: blockingScreens.reduce(
        (sum, item) => sum + item.blockingViolations.length,
        0,
      ),
    },
    screens: results,
  }

  fs.mkdirSync(OUTPUT_DIR, { recursive: true })
  const reportPath = path.join(OUTPUT_DIR, 'screen-audit-report.json')
  fs.writeFileSync(reportPath, JSON.stringify(report, null, 2), 'utf8')

  console.log(`Wrote accessibility report: ${reportPath}`)

  if (blockingScreens.length > 0) {
    console.error(
      `Accessibility gate failed: ${blockingScreens.length} screen(s) contain critical WCAG AA or focus regressions.`,
    )
    process.exit(1)
  }

  console.log('Accessibility screen audit passed.')
}

run().catch((error) => {
  console.error('Accessibility screen audit failed with an execution error.')
  console.error(error)
  process.exit(1)
})
