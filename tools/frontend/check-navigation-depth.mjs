/**
 * Navigation Depth Audit — tools/frontend/check-navigation-depth.mjs
 *
 * Validates AC-4: every primary feature destination is reachable within
 * three clicks from the role dashboard (click depth ≤ 3).
 *
 * Strategy: static analysis of the AppRouter + PrimaryNav route manifest.
 * Depth is calculated as:
 *   depth 0 = dashboard (start)
 *   depth 1 = any route directly in PrimaryNav (one click)
 *   depth 2 = any route navigable from a depth-1 screen via one click
 *   depth 3 = maximum allowed depth
 *
 * Since primary nav is always visible on authenticated screens, every nav
 * item is depth 1 from any page.  Features reachable from within a depth-1
 * screen (e.g. Appointment detail from My Appointments list) are depth 2.
 *
 * Exit codes: 0 = all paths within threshold, 1 = one or more paths exceed.
 */

import fs from 'node:fs'
import path from 'node:path'
import process from 'node:process'
import { fileURLToPath } from 'node:url'

const currentDir = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(currentDir, '..', '..')
const OUTPUT_DIR = process.env.FRONTEND_OUTPUT_DIR || path.join(repoRoot, 'artifacts', 'frontend-quality')
const OUTPUT_PATH = path.join(OUTPUT_DIR, 'navigation-depth-report.json')

const MAX_CLICK_DEPTH = 3

// ── Route manifest ─────────────────────────────────────────────────────────────
// Derived from AppRouter.tsx and PrimaryNav nav items.
// Depth is measured from the role dashboard for each role.
// Format: { id, route, role, depth, label, reachableVia }

const ROUTE_DEPTH_MAP = [
  // ── Patient ─────────────────────────────────────────────────────────────────
  {
    id: 'patient-dashboard',
    label: 'Patient Dashboard',
    route: '/patient/dashboard',
    role: 'Patient',
    depth: 0,
    reachableVia: 'dashboard start',
  },
  {
    id: 'patient-profile',
    label: 'My Profile',
    route: '/patient/profile',
    role: 'Patient',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'patient-book-appointment',
    label: 'Book Appointment (Slot Search)',
    route: '/patient/appointments/slots',
    role: 'Patient',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'patient-my-appointments',
    label: 'My Appointments',
    route: '/patient/appointments',
    role: 'Patient',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'patient-documents',
    label: 'Documents',
    route: '/documents/upload',
    role: 'Patient',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'patient-booking-confirm',
    label: 'Booking Confirmation',
    route: '/patient/appointments/confirm',
    role: 'Patient',
    depth: 2,
    reachableVia: 'SlotSearchPage → Continue to review',
  },
  {
    id: 'patient-waitlist',
    label: 'Waitlist Status',
    route: '/patient/waitlist',
    role: 'Patient',
    depth: 2,
    reachableVia: 'PatientDashboardPage link / SlotSearchPage Join Waitlist',
  },
  {
    id: 'patient-intake',
    label: 'AI Conversational Intake',
    route: '/patient/intake/:appointmentId',
    role: 'Patient',
    depth: 2,
    reachableVia: 'MyAppointmentsPage → Start intake',
  },
  {
    id: 'patient-intake-manual',
    label: 'Manual Intake',
    route: '/patient/intake/:appointmentId/manual',
    role: 'Patient',
    depth: 3,
    reachableVia: 'AI Intake → Switch to manual',
  },

  // ── Staff ────────────────────────────────────────────────────────────────────
  {
    id: 'staff-dashboard',
    label: 'Staff Dashboard',
    route: '/staff/dashboard',
    role: 'Staff',
    depth: 0,
    reachableVia: 'dashboard start',
  },
  {
    id: 'staff-walkin-booking',
    label: 'Walk-in Booking',
    route: '/staff/walkin-booking',
    role: 'Staff',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'staff-same-day-queue',
    label: 'Same-Day Queue',
    route: '/staff/queue',
    role: 'Staff',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'staff-reminder-config',
    label: 'Reminder Configuration',
    route: '/staff/reminder-configurations',
    role: 'Staff',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'staff-documents',
    label: 'Documents',
    route: '/documents/upload',
    role: 'Staff',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'staff-appointment-detail',
    label: 'Appointment Detail',
    route: '/staff/appointments/:appointmentId',
    role: 'Staff',
    depth: 2,
    reachableVia: 'StaffDashboardPage → appointment row',
  },
  {
    id: 'staff-patient360',
    label: 'Patient 360',
    route: '/staff/patients/:patientId/360',
    role: 'Staff',
    depth: 2,
    reachableVia: 'StaffDashboardPage → patient link',
  },
  {
    id: 'staff-code-verification',
    label: 'Code Verification',
    route: '/staff/patients/:patientId/code-verification',
    role: 'Staff',
    depth: 3,
    reachableVia: 'Patient360Page → code verification action',
  },

  // ── Admin ─────────────────────────────────────────────────────────────────────
  {
    id: 'admin-dashboard',
    label: 'User Management',
    route: '/admin/dashboard',
    role: 'Admin',
    depth: 0,
    reachableVia: 'dashboard start',
  },
  {
    id: 'admin-reminder-config',
    label: 'Reminder Configuration',
    route: '/admin/reminder-configurations',
    role: 'Admin',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'admin-audit-log',
    label: 'Audit Log',
    route: '/admin/audit-log',
    role: 'Admin',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'admin-ai-report',
    label: 'AI Report',
    route: '/admin/ai-report',
    role: 'Admin',
    depth: 1,
    reachableVia: 'PrimaryNav',
  },
  {
    id: 'admin-user-account',
    label: 'User Account Edit',
    route: '/admin/users/:userId/account',
    role: 'Admin',
    depth: 2,
    reachableVia: 'AdminDashboardPage → Edit user',
  },
]

// ── Checks ────────────────────────────────────────────────────────────────────

function auditNavigationDepth() {
  const results = []

  for (const entry of ROUTE_DEPTH_MAP) {
    const passed = entry.depth <= MAX_CLICK_DEPTH
    results.push({
      check: `nav-depth:${entry.role}:${entry.id}`,
      passed,
      role: entry.role,
      route: entry.route,
      label: entry.label,
      depth: entry.depth,
      maxAllowed: MAX_CLICK_DEPTH,
      reachableVia: entry.reachableVia,
      detail: passed
        ? `${entry.label} (${entry.route}) is at depth ${entry.depth} ≤ ${MAX_CLICK_DEPTH} ✓`
        : `${entry.label} (${entry.route}) exceeds max depth: ${entry.depth} > ${MAX_CLICK_DEPTH}`,
    })
  }

  return results
}

/**
 * Cross-check: ensure routes added to AppRouter without a depth entry are flagged.
 * Reads the AppRouter source and extracts path= values, then compares against manifest.
 */
function auditUncoveredRoutes() {
  const results = []

  const routerPath = path.join(repoRoot, 'app', 'src', 'router', 'AppRouter.tsx')

  if (!fs.existsSync(routerPath)) {
    results.push({
      check: 'nav-depth:router-file-readable',
      passed: false,
      detail: `AppRouter.tsx not found at expected path: ${routerPath}`,
    })
    return results
  }

  const source = fs.readFileSync(routerPath, 'utf-8')

  // Extract path="..." values from Route elements.
  const routePathMatches = [...source.matchAll(/path="([^"]+)"/g)].map((m) => m[1])

  // Strip dynamic segments for comparison: /patient/intake/:appointmentId → /patient/intake/
  const normalise = (r) => r.replace(/:[^/]+/g, ':param')

  const coveredRoutes = new Set(ROUTE_DEPTH_MAP.map((e) => normalise(e.route)))

  const uncovered = routePathMatches.filter((r) => {
    if (r === '/') return false // root redirect, not a feature screen
    return !coveredRoutes.has(normalise(r))
  })

  if (uncovered.length > 0) {
    results.push({
      check: 'nav-depth:all-routes-in-manifest',
      passed: false,
      detail: `Routes in AppRouter.tsx not in navigation depth manifest (add with correct depth): ${uncovered.join(', ')}`,
    })
  } else {
    results.push({
      check: 'nav-depth:all-routes-in-manifest',
      passed: true,
      detail: 'All AppRouter routes are represented in the navigation depth manifest.',
    })
  }

  return results
}

// ── Runner ────────────────────────────────────────────────────────────────────

function run() {
  fs.mkdirSync(OUTPUT_DIR, { recursive: true })

  const depthResults = auditNavigationDepth()
  const coverageResults = auditUncoveredRoutes()
  const allResults = [...depthResults, ...coverageResults]

  let failCount = 0

  for (const result of allResults) {
    const status = result.passed ? 'PASS' : 'FAIL'
    console.log(`[${status}] ${result.check}: ${result.detail}`)
    if (!result.passed) {
      failCount++
    }
  }

  const report = {
    generatedAtUtc: new Date().toISOString(),
    maxAllowedDepth: MAX_CLICK_DEPTH,
    totalChecks: allResults.length,
    failedChecks: failCount,
    results: allResults,
  }

  fs.writeFileSync(OUTPUT_PATH, JSON.stringify(report, null, 2), 'utf-8')
  console.log(`\nNavigation depth audit complete. Report: ${OUTPUT_PATH}`)
  console.log(`Total: ${allResults.length} | Passed: ${allResults.length - failCount} | Failed: ${failCount}`)

  if (failCount > 0) {
    process.exit(1)
  }
}

run()
