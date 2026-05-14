# Bug Fix Task - Unauthorized Banner Visible on Booking Page

## Bug Report Reference
- Bug ID: bug_unauthorized_message_booking
- Source: User report: "I can able to see the Unauthorized message in book an appointment."
- Mode: New file creation
- Reference: SCR-005 wireframe (`wireframe-SCR-005-slot-search.html`) does not include an in-page unauthorized error banner.

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Major UX drift from SCR-005 booking shell behavior
- Environment: Frontend booking page at `/patient/appointments/slots`

### Reproduction
1. Open booking page `/patient/appointments/slots`.
2. Observe page initialization and auto-search behavior.
3. Expected: Booking shell loads without an in-page unauthorized banner.
4. Actual: "You are not authenticated. Please sign in again." appears as critical banner on the page.

### Root Cause Analysis
- Immediate trigger: `executeSearch()` in `SlotSearchPage` set `pageError` to unauthorized text whenever `session?.accessToken` was absent.
- Underlying cause: Auto-search was introduced to run on filter readiness, but it was not gated by access token availability; transient session/token states surfaced as a user-facing page error.
- Why not caught earlier: Booking shell audit did not verify that unauthorized banner text is absent from SCR-005.

### Impact Assessment
- Affected feature: Booking page shell rendering and initial user experience.
- User impact: Users see a misleading unauthorized failure message while on booking page flow.
- Data/security/perf impact: No data integrity or security regression. Performance unaffected.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Suppress booking-page unauthorized banner on missing token in auto-search path | Code change | Prevents false critical error banner in SCR-005 shell |
| Gate auto-search effect by `session.accessToken` availability | Code change | Avoids triggering search before authentication context is ready |
| Add audit check for unauthorized banner absence | Test change | Prevents recurrence with automated shell parity verification |
| Build + shell audit rerun | Validation | Confirms implementation and regression protection |

## Expected File Changes
- `app/src/pages/booking/SlotSearchPage.tsx`
  - In `executeSearch`, replaced unauthorized `setPageError(...)` with safe no-banner behavior when token is absent.
  - In auto-search `useEffect`, added early return when `session?.accessToken` is unavailable.
  - Updated effect dependencies to include `session?.accessToken`.
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `checkNoUnauthorizedBanner(page)`.
  - Added result check key: `booking-page-hides-unauthorized-banner`.
  - Wired the check into overall booking shell assertions.

## Validation Evidence
- Frontend build: passed (`npm run build`).
- Booking shell audit: passed with `totalChecks: 16`, `failedChecks: 0`.
- Audit includes new check: `booking-page-hides-unauthorized-banner` passed.
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert `SlotSearchPage.tsx` token guard and auto-search gate changes.
2. Revert `run-booking-shell-audit.mjs` unauthorized-banner check.
3. Run `npm run build` to verify rollback compiles.
4. Re-run booking shell audit to verify baseline behavior.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Minimal fix implemented in booking page logic
- [x] Regression check added to shell audit
- [x] Build validation completed
- [x] Audit validation completed with zero failures
