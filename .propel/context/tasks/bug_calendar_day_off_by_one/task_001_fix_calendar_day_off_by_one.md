# Bug Fix Task - Calendar Day Selection Off-by-One (25 becomes 24)

## Bug Report Reference
- Bug ID: bug_calendar_day_off_by_one
- Source: User report: selecting day 25 switches to 24 and blocks booking scenario.
- Mode: New file creation
- Reference: SCR-005 booking calendar day selection.

## Triage Summary

### Issue Classification
- Priority: Critical
- Severity: Blocking appointment booking scenario
- Environment: Booking page `/patient/appointments/slots`

### Reproduction
1. Open booking calendar and click an available day (example: 25).
2. Expected: selected day remains 25 and slot search runs for 25.
3. Actual: selected date shifts to previous day (24), causing wrong-day booking context.

### Root Cause Analysis
- Immediate trigger: date string generation used `toISOString().slice(0, 10)` from local Date instances.
- Underlying cause: UTC conversion introduced timezone shift during local calendar day serialization.
- Why not caught earlier: audit checked day visibility and actionability but not label/date parity against rendered day number.

### Impact Assessment
- Affected feature: day selection in booking calendar.
- User impact: wrong day selected, blocking intended booking date.
- Data/security/perf impact: no security or performance impact.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Replace UTC-based date serialization with local `YYYY-MM-DD` formatter | Code change | Prevent timezone day-shift on selected date |
| Apply local date formatter in `SlotResultsGrid` calendar day generation | Code change | Ensure clicked day maps to same date value |
| Apply local date formatter in `SlotSearchPage` defaults and placeholder day generation | Code change | Keep all booking date flows consistent |
| Add audit check `calendar-day-labels-match-rendered-day` | Test change | Detect off-by-one regressions immediately |
| Build + shell audit rerun | Validation | Verify blocker resolved and no regressions |

## Expected File Changes
- `app/src/components/booking/SlotResultsGrid.tsx`
  - Added `toLocalDateString(date)` helper.
  - Replaced UTC-based formatting in `toIsoDate` and month-cell `isoDate` generation.
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Added `toLocalDateString(date)` helper.
  - Updated `toDateInputValue` to local formatter.
  - Updated placeholder cell `isoDate` generation to local formatter.
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `calendar-day-labels-match-rendered-day` assertion.

## Validation Evidence
- Frontend build: passed.
- Booking shell audit: passed with `totalChecks: 21`, `failedChecks: 0`.
- New checks passed:
  - `calendar-available-days-actionable`
  - `calendar-day-labels-match-rendered-day`
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert local formatter changes in `SlotResultsGrid.tsx` and `SlotSearchPage.tsx`.
2. Revert new audit parity check.
3. Run build and booking shell audit to verify rollback behavior.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Off-by-one source fixed (UTC conversion removed)
- [x] Date selection parity check added
- [x] Build validation completed
- [x] Audit validation completed
