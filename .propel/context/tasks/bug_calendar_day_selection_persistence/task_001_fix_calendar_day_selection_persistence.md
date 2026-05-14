# Bug Fix Task - Calendar Day Selection Not Persisting

## Bug Report Reference
- Bug ID: bug_calendar_day_selection_persistence
- Source: User report: still not able to select day; selecting available day changes to previous/other day and blocks booking.
- Mode: New file creation
- Reference: SCR-005 calendar day selection must persist exactly on chosen day.

## Triage Summary

### Issue Classification
- Priority: Critical
- Severity: Blocking booking scenario
- Environment: Booking page `/patient/appointments/slots`

### Reproduction
1. Open booking page and click an available calendar day.
2. Expected: clicked day remains selected and preferred date input matches that day.
3. Actual: day selection did not persist reliably in all states, blocking scenario progression.

### Root Cause Analysis
- Immediate trigger: inconsistent day actionability across placeholder/results states and timezone-sensitive date serialization.
- Underlying cause:
  - Some day states were rendered non-actionable.
  - Date serialization relied on UTC conversion in earlier path, creating off-by-one risk.
- Why not caught earlier: previous checks validated visibility and rough actionability, but not that click updates preferred-date exactly.

### Impact Assessment
- Affected feature: calendar day selection for slot search.
- User impact: blocked from selecting intended date for booking.
- Data/security/perf impact: none.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Make day cells actionable in both placeholder and results states | Code change | Removes interaction blockers |
| Keep local-date formatting for all day serialization | Code change | Prevents timezone off-by-one day drift |
| Add audit check for click-to-input date update parity | Test change | Guarantees selected day persists in input state |
| Build + shell audit rerun | Validation | Confirms blocker resolved end-to-end |

## Expected File Changes
- `app/src/components/booking/SlotResultsGrid.tsx`
  - Calendar day buttons are actionable for all day states.
  - `onSelectDate` callback receives day local ISO string.
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Placeholder days are actionable.
  - `handleCalendarDateSelect` updates `fromDate`/`toDate`, clears slot selection and stale errors.
  - Local date formatter used for day generation/defaults.
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `calendar-day-selection-updates-preferred-date`.
  - Added/retained day parity checks for actionable buttons and label/date consistency.

## Validation Evidence
- Frontend build: passed.
- Booking shell audit: passed with `totalChecks: 22`, `failedChecks: 0`.
- Critical checks passed:
  - `calendar-available-days-actionable`
  - `calendar-day-labels-match-rendered-day`
  - `calendar-day-selection-updates-preferred-date`
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert calendar button/actionability changes in `SlotResultsGrid.tsx` and `SlotSearchPage.tsx`.
2. Revert new interaction audit check in shell audit script.
3. Run build and shell audit to verify rollback behavior.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Day selection actionability fixed
- [x] Date persistence parity check added
- [x] Build validation completed
- [x] Audit validation completed
