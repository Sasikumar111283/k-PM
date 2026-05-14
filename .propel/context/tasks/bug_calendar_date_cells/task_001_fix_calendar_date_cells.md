# Bug Fix Task - Calendar Date Cells Missing Under Weekday Row

## Bug Report Reference
- Bug ID: bug_calendar_date_cells
- Source: User report: "Still I couldn't see the date column under the calendar. like 1 to 30 days in the month."
- Mode: New file creation
- Reference: SCR-005 wireframe expects day numbers visible under weekday labels.

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Major UX mismatch in booking calendar discoverability
- Environment: Booking page `/patient/appointments/slots`

### Reproduction
1. Open booking page and view right-side calendar in default state.
2. Expected: weekday header + month day cells (1..28/29/30/31).
3. Actual: weekday labels rendered but day cells were missing in placeholder state.

### Root Cause Analysis
- Immediate trigger: placeholder calendar section in `SlotSearchPage.tsx` rendered only weekday labels.
- Underlying cause: day-cell rendering logic existed in `SlotResultsGrid` (post-result state) but not in pre-result placeholder.
- Why not caught earlier: audit checked calendar outlet visibility and legend text, but did not assert day-cell presence.

### Impact Assessment
- Affected feature: booking calendar visualization.
- User impact: patients cannot see month dates before slots load.
- Data/security/perf impact: none.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Add placeholder month day-cell generation in `SlotSearchPage` | Code change | Ensures day numbers always visible in default state |
| Render day cells under weekday row in placeholder calendar | Code change | Matches SCR-005 calendar layout expectations |
| Add shell-audit day-cell assertion (`calendar-date-cells-visible`) | Test change | Prevents regression of missing date cells |
| Build + booking shell audit rerun | Validation | Confirms no regressions and requirement met |

## Expected File Changes
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Added `placeholderCalendarCells` memo with month day generation.
  - Added rendering of `.slot-calendar-cell` entries in placeholder grid.
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `calendar-date-cells-visible` check requiring >= 28 date cells.

## Validation Evidence
- Frontend build: passed.
- Booking shell audit: passed with `totalChecks: 19`, `failedChecks: 0`.
- New check passed: `calendar-date-cells-visible`.
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert placeholder day-cell rendering in `SlotSearchPage.tsx`.
2. Revert `calendar-date-cells-visible` audit check.
3. Run build and booking shell audit to validate rollback state.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Placeholder date cells added
- [x] Regression check added
- [x] Build validation completed
- [x] Audit validation completed
