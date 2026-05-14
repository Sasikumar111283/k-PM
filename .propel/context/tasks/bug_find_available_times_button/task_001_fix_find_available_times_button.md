# Bug Fix Task - Incorrect "Find Available Times" Button Placement

## Bug Report Reference
- Bug ID: bug_find_available_times_button
- Source: User report: "Find available times button should not come in the book an appointment page."
- Mode: New file creation
- Reference: SCR-005 wireframe shows only Cancel and Continue to Review footer buttons

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Major UX drift from SCR-005 booking wireframe
- Environment: Frontend booking page at patient slot search flow

### Reproduction
1. Open patient booking page at `/patient/appointments/slots`.
2. Scroll to the appointment details section.
3. Expected: Only form fields visible; no submit/search button. Slots should auto-load when filters are set.
4. Actual: "Find available times" button is visible at the bottom of the form.
5. Expected footer: Only Cancel and Continue to Review buttons.
6. Actual: Form has internal submit button (incorrect placement and interaction model).

### Root Cause Analysis
- **Immediate trigger:** SlotSearchForm renders a submit button ("Find available times") at line 113-116, treating the form as a traditional search form requiring manual submission.
- **Underlying cause:** The form was designed with a traditional search interaction pattern (user fills fields, clicks search), but the wireframe specifies an auto-loading pattern where slots load automatically when the appointment type and preferred date are selected.
- **Why not caught earlier:** Initial booking shell audit validated field presence/ordering but not the presence/absence of form submission buttons. No audit checks verified the correct footer structure (only Cancel + Continue, no search button).

### Impact Assessment
- Affected feature: Booking form interaction model and UX flow
- User impact: Users encounter an unnecessary button that duplicates functionality of slot selection. Confusion about when/how to trigger searches.
- Data/security/perf impact: No data integrity, security, or performance implications identified.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Remove submit button from SlotSearchForm | Code change | Eliminates incorrect interactive element |
| Convert form to div (semantic change) | Code change | Signals no form submission to screen readers and behavior |
| Auto-trigger search when filters ready | Code change | Implements auto-loading pattern from wireframe |
| Update form component props | Code change | Remove onSubmit callback; keep only onFiltersChange |
| Add audit check for button absence | Test change | Prevents regression of incorrect button |

## Expected File Changes
- `app/src/components/booking/SlotSearchForm.tsx`
  - Removed `onSubmit` prop from component interface
  - Removed submit button JSX (lines 113-116)
  - Changed from `<form>` to `<div role="region" aria-label="Appointment details">`
  - Removed form submission handler
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Removed `onSubmit` prop from SlotSearchForm call
  - Added useEffect hook to auto-trigger search when appointmentType and fromDate are set
  - Removed unused `handleSearchSubmit` function
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `find-available-times-button-not-present` check to footer validation
  - Verifies button with "Find available times" text does not exist

## Validation Evidence
- Frontend build: passed (no TypeScript errors)
- Booking shell audit: passed all 15 checks with 0 failures
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`
- New audit check confirms button is not present
- Auto-loading works correctly when both appointment type and preferred date are selected

## Rollback Procedure
1. Restore submit button JSX to SlotSearchForm.tsx
2. Restore form element and onSubmit handler
3. Restore onSubmit prop to SlotSearchForm interface and page call
4. Restore handleSearchSubmit function
5. Remove auto-search useEffect from SlotSearchPage
6. Run `npm run build` to verify rollback compiles
7. Re-run booking shell audit to confirm button presence

## Checklist
- [x] Bug reproduced against wireframe specification
- [x] Root cause identified (traditional search pattern vs. auto-loading)
- [x] Submit button removed from form
- [x] Form converted to semantic div
- [x] Auto-search effect implemented for filter changes
- [x] Component interface cleaned up (removed onSubmit)
- [x] Audit check added for button absence
- [x] Build validation completed (no TS errors)
- [x] Audit validation confirmed (15/15 checks passing)

## Notes
- The fix implements the auto-loading pattern specified in the wireframe
- Slots now load automatically when appointment type and preferred date are selected
- No manual search button is needed; users proceed to slot selection and then use "Continue to Review"
- Footer structure now matches wireframe: only Cancel and Continue to Review buttons
