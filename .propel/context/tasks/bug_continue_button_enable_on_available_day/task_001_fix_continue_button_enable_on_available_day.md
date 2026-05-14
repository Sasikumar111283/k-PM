# Bug Fix Task - Continue Button Not Enabling After Selecting Available Day

## Bug Report Reference
- Bug ID: bug_continue_button_enable_on_available_day
- Source: User report: Continue to review should enable when available day is selected.
- Mode: New file creation
- Reference: SCR-005 booking flow progression from day selection to review step.

## Triage Summary

### Issue Classification
- Priority: Critical
- Severity: Blocking progression to next step
- Environment: Booking page `/patient/appointments/slots`

### Reproduction
1. Select an available day in booking calendar.
2. Expected: `Continue to review` enabled so user can proceed.
3. Actual: Continue remained disabled in affected paths.

### Root Cause Analysis
- Immediate trigger: footer enablement relied on slot-selection state while day-selection flow could leave slot unselected.
- Underlying cause: state race/path mismatch between calendar day selection, result refresh, and footer button disable condition.
- Why not caught earlier: prior checks focused on day actionability and date input updates, not explicit continue-state eligibility under available-day condition.

### Impact Assessment
- Affected feature: booking step progression.
- User impact: cannot proceed to review after selecting day, blocking booking workflow.
- Data/security/perf impact: none.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Auto-select first slot on search result when needed | Code change | Ensures progression state exists after day selection |
| Update footer button enablement condition to slot availability | Code change | Enable continue when selected day has available slots |
| Ensure click path sets fallback slot before navigation | Code change | Prevents navigation without slot context |
| Update shell audit footer assertion | Test change | Verify continue enabled under available-day condition |
| Build + audit rerun | Validation | Confirm blocker resolved and no regressions |

## Expected File Changes
- `app/src/pages/booking/SlotSearchPage.tsx`
  - On successful search, auto-select first slot if no preserved slot exists.
  - Continue button disabled only when no slots are available.
  - Continue click sets fallback first slot when needed before navigate.
- `tools/frontend/run-booking-shell-audit.mjs`
  - Footer check now validates continue is enabled when selected day has available slots.

## Validation Evidence
- Frontend build: passed.
- Booking shell audit: passed with `totalChecks: 22`, `failedChecks: 0`.
- Footer check passed:
  - `booking-footer-continue-enabled-after-available-day-selection`
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert footer enablement and fallback slot changes in `SlotSearchPage.tsx`.
2. Revert updated footer audit assertion.
3. Run build + audit to validate rollback.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Continue enablement fixed for available-day path
- [x] Footer progression path stabilized
- [x] Build validation completed
- [x] Audit validation completed
