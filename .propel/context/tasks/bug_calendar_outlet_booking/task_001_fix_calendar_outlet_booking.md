# Bug Fix Task - Calendar Outlet Missing on Booking Page

## Bug Report Reference
- Bug ID: bug_calendar_outlet_booking
- Source: User report: "I couldn't able to find the calendar outlet in the book an appointment."
- Mode: New file creation
- Reference: SCR-005 wireframe requires a right-side calendar panel (month heading, calendar grid, and legend).

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Major UX drift from SCR-005 wireframe
- Environment: Frontend booking page `/patient/appointments/slots`

### Reproduction
1. Open booking page `/patient/appointments/slots`.
2. Inspect right-side area intended for calendar + slots.
3. Expected: Calendar outlet with month title, day grid, and legend (Available/Selected/Booked).
4. Actual: Only slot cards or placeholder appears; no calendar outlet is rendered.

### Root Cause Analysis
- Immediate trigger: `SlotResultsGrid` rendered only available-times content and omitted calendar outlet UI.
- Underlying cause: Earlier refactors focused on fields and CTA behavior, but no calendar component was introduced for SCR-005 parity.
- Why not caught earlier: Existing shell audit did not include calendar outlet assertions.

### Impact Assessment
- Affected feature: Booking shell visual parity and date discoverability.
- User impact: Users cannot view calendar outlet to understand day-level availability context.
- Data/security/perf impact: No data integrity or security impact.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Add calendar outlet section in `SlotResultsGrid` | Code change | Restore SCR-005 right-side calendar panel |
| Render month heading, day grid, state-colored cells, and legend | Code change | Match wireframe semantics and visibility expectations |
| Keep calendar visible for both empty and non-empty results | Code change | Ensure outlet always discoverable |
| Add shell audit checks for calendar outlet and legend | Test change | Prevent regression in future updates |
| Build validation | Validation | Ensure compile integrity after UI changes |

## Expected File Changes
- `app/src/components/booking/SlotResultsGrid.tsx`
  - Added calendar outlet helpers (`toIsoDate`, `buildMonthCells`, `renderCalendarOutlet`).
  - Added visible calendar outlet before results content in both empty and populated states.
  - Added semantic labels: `Calendar outlet`, `Appointment calendar`, and legend labels.
- `app/src/components/booking/slot-search.css`
  - Added calendar-specific styles:
    - `.slot-calendar-panel`
    - `.slot-calendar-heading`
    - `.slot-calendar-grid`
    - `.slot-calendar-weekday`
    - `.slot-calendar-cell-*`
    - `.slot-calendar-legend`
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `checkCalendarOutlet(page)`.
  - Added checks:
    - `calendar-outlet-visible`
    - `calendar-legend-visible`

## Validation Evidence
- Frontend build: passed (`npm run build`).
- Booking shell audit: passed with `totalChecks: 18`, `failedChecks: 0`.
- Calendar checks passed:
  - `calendar-outlet-visible`
  - `calendar-legend-visible`
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`.

## Rollback Procedure
1. Revert calendar helper/render logic in `SlotResultsGrid.tsx`.
2. Revert calendar CSS additions in `slot-search.css`.
3. Revert `checkCalendarOutlet` and call-site additions in shell audit script.
4. Run `npm run build` to verify rollback compiles.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified
- [x] Calendar outlet UI added
- [x] Wireframe legend states added
- [x] Regression checks added
- [x] Build validation completed
- [x] Booking shell audit rerun confirmation completed
