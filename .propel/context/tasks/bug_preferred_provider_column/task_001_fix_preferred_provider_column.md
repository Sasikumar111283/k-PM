# Bug Fix Task - Preferred Provider Optional Column Missing

## Bug Report Reference
- Bug ID: bug_preferred_provider_column
- Source: User report: "I could you able to find the column for this - Preferred provider (optional) can you fix it and confirm?"
- Mode: New file creation

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Major UX drift from SCR-005 booking wireframe
- Environment: Frontend booking page at patient slot search flow

### Reproduction
1. Open patient booking page at `/patient/appointments/slots`.
2. Check the appointment details card.
3. Expected: `Preferred provider (optional)` select is present with wireframe options.
4. Actual: Field is missing.

### Root Cause Analysis
- Immediate trigger: `SlotSearchForm` rendered appointment type and date fields only.
- Underlying cause: During shell refactor, provider field from SCR-005 was omitted and no audit assertion existed for it.
- Why not caught earlier: Existing booking shell audit validated heading/stepper/section/footer only, not provider field presence/options.

### Impact Assessment
- Affected feature: Booking form discoverability and parity with SCR-005.
- User impact: Patients cannot set optional provider preference from booking UI.
- Data/security/perf impact: No data integrity/security/performance risk identified.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Add `Preferred provider (optional)` select to booking form | Code change | Restores missing field required by SCR-005 wireframe |
| Add provider option list matching wireframe labels | Code change | Ensures expected choices are visible and clear |
| Extend booking shell audit with provider checks | Test change | Prevents regression by verifying field and options in automation |
| Build validation | Validation | Confirms no compile regressions after UI/test updates |

## Expected File Changes
- `app/src/components/booking/SlotSearchForm.tsx`
  - Added `Preferred provider (optional)` select (`#slot-provider`) with options:
    - Any available provider
    - Dr. Michael Chen
    - Dr. Priya Patel
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added checks:
    - `preferred-provider-field-visible`
    - `preferred-provider-options-match-wireframe`

## Validation Plan
- Frontend build: `npm run build` in `app/`.
- Booking shell audit: `npm run frontend:booking-shell-audit` with active dev server.
- Manual smoke check: booking form shows provider field and option list.

## Rollback Procedure
1. Revert edits in `SlotSearchForm.tsx` and `run-booking-shell-audit.mjs`.
2. Run `npm run build` to verify rollback compiles.
3. Re-run booking shell audit to validate prior state.

## Checklist
- [x] Bug reproduced
- [x] Root cause identified with affected files
- [x] UI fix implemented
- [x] Regression test coverage added
- [x] Build validation completed
- [ ] Audit rerun confirmed in stable shell output

## Notes
- Build succeeded after fix.
- Audit command started, but this shell session did not emit final pass/fail lines; report file remained unchanged from prior run.
