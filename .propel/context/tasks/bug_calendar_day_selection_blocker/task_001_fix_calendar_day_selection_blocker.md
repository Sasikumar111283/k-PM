# Bug Fix Task - Calendar Day Selection Blocker

## Bug Report Reference
- Bug ID: bug_calendar_day_selection_blocker
- Source: User report: "Days are displayed but I couldn't select them. This is blocking scenarios."
- Mode: New file creation
- Reference: SCR-005 calendar should support selecting day options when available.

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Blocking UX defect
- Environment: Booking page `/patient/appointments/slots`

### Reproduction
1. Open booking page and view calendar day options.
2. Attempt to click/select a day from calendar.
3. Expected: Selecting a day updates preferred date and refreshes slots.
4. Actual: Day cells were static, non-interactive spans.

### Root Cause Analysis
- Immediate trigger: Calendar day cells rendered as `<span>` with no click action.
- Underlying cause: `SlotResultsGrid` had no date selection callback to mutate `fromDate/toDate`.
- Why not caught earlier: Previous audits checked visibility but not interactivity.

### Impact Assessment
- Affected feature: Date selection path in booking flow.
- User impact: Booking scenario blocked because users cannot change day via calendar.
- Data/security/perf impact: None.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Convert selectable calendar days to buttons | Code change | Makes available/selected days actionable |
| Add date-selection callback from results grid to page | Code change | Updates filters and triggers refresh via existing auto-search flow |
| Make placeholder selected day actionable | Code change | Consistent behavior before and after results load |
| Add actionable-day audit check | Test change | Prevents interactivity regression |
| Build + shell audit rerun | Validation | Confirms blocker resolved and no regressions |

## Expected File Changes
- `app/src/components/booking/SlotResultsGrid.tsx`
  - Added `onSelectDate` prop.
  - Calendar cells now include `isoDate` and render actionable buttons for `available/selected` states.
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Added `handleCalendarDateSelect` to update `fromDate/toDate`, clear errors/page error, clear selected slot.
  - Placeholder selected day now rendered as button and wired to same handler.
  - Passed `onSelectDate` to `SlotResultsGrid`.
- `app/src/components/booking/slot-search.css`
  - Added `.slot-calendar-day-button` and focus styles.
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `calendar-available-days-actionable` check.

## Validation Evidence
- Frontend build: passed.
- Booking shell audit: passed with `totalChecks: 20`, `failedChecks: 0`.
- New interactivity check passed: `calendar-available-days-actionable`.
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert button rendering and callback wiring in `SlotResultsGrid.tsx` and `SlotSearchPage.tsx`.
2. Revert `.slot-calendar-day-button` styles.
3. Revert actionable audit check.
4. Run build + audit to verify rollback.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Calendar days made selectable
- [x] Date selection wired to filter update
- [x] Regression test check added
- [x] Build validation completed
- [x] Audit validation completed
