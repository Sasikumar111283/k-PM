# Bug Fix Task — My Appointments UI Figma Parity (SCR-007)

## Bug Report Reference
- Bug ID: `bug_confirm_not_in_my_appointments`
- Source: User report (post-fix): booked appointment is visible, but card layout does not match Figma
- Wireframe: `/.propel/context/wireframes/Hi-Fi/wireframe-SCR-007-my-appointments.html`

## Issue Classification
- Priority: High
- Severity: Major UX mismatch in core booking confirmation journey
- Environment: `http://localhost:5173/patient/appointments`

## Steps to Reproduce
1. Book an appointment and navigate to My Appointments.
2. Compare the rendered card with SCR-007 wireframe.
3. Expected: Date block + appointment type + detailed meta line + reference + status/actions.
4. Actual: Compact grid card style with missing visual hierarchy and different action presentation.

## Root Cause Analysis
- File: `app/src/pages/patient/MyAppointmentsPage.tsx`
- File: `app/src/components/booking/my-appointments.css`
- Cause: Existing implementation used a generic grid-card layout (`my-appointments-card`) not aligned with SCR-007 appointment card structure (`appt-card`, `appt-date-block`, `appt-actions`).

## Fix Overview
Implement SCR-007 card structure and matching styles:
- Vertical list of cards
- Date block (day/month)
- Type + details row + `Ref:` row
- Status badge with action row (`Complete Intake`, `Reschedule`, `Cancel`)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/pages/patient/MyAppointmentsPage.tsx` | Replace card markup with SCR-007 style structure and metadata helpers |
| MODIFY | `app/src/components/booking/my-appointments.css` | Add SCR-007 classes (`appt-*`, `badge-*`) and list/card styling |

## Implementation Validation Strategy
- [ ] Booked appointment appears as card with date block (`22`, `Jan`) and type heading
- [ ] Details line renders as `9:00 AM · Dr. Michael Chen · Primary Care · In-person` for general check-up
- [ ] Reference row renders `Ref: <id>`
- [ ] Action row includes `Confirmed`, `Complete Intake`, `Reschedule`, `Cancel`
- [ ] Mobile layout remains responsive
- [ ] Type check passes (`npx tsc --noEmit`)

## Implementation Checklist
- [x] Refactor card JSX structure to SCR-007 parity
- [x] Add date/metadata formatting helpers
- [x] Add SCR-007 appointment card styles in CSS
- [x] Preserve existing cancel/reschedule/swap notification behavior
- [x] Run TypeScript check successfully
