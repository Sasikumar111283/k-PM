# Bug Fix Task - Preferred Date Field Ordering and Positioning

## Bug Report Reference
- Bug ID: bug_preferred_date_column
- Source: User report: "Preferred date needs to come on behalf of From date to Date and also this column should display above the Insurance ID field."
- Mode: New file creation

## Triage Summary

### Issue Classification
- Priority: High
- Severity: Major UX drift from SCR-005 booking wireframe
- Environment: Frontend booking page at patient slot search flow

### Reproduction
1. Open patient booking page at `/patient/appointments/slots`.
2. Check the appointment details section.
3. Expected: Fields appear in order: Appointment type → Preferred provider (optional) → **Preferred date** → Insurance ID
4. Actual: Fields appear as: Appointment type → Preferred provider (optional) → Insurance ID → From date/To date (in grid)

### Root Cause Analysis
- **Immediate trigger:** SlotSearchForm renders Insurance ID field immediately after Preferred provider, followed by a grid with From date and To date inputs positioned below Insurance ID (lines 75-128).
- **Underlying cause:** The form was built to support a date range search (typical for filtering across multiple days), but the wireframe specifies a single "Preferred date" field. The field ordering and structure don't match the design specification. Additionally, the form lacks a mechanism to display Preferred date as a single field replacing the date range.
- **Why not caught earlier:** Booking shell audit validated field presence (provider, insurance, footer) but not field ordering or the specific structure of date inputs. Prior audit checks didn't include ordering assertions against the wireframe layout sequence.

### Impact Assessment
- Affected feature: Booking form discoverability and layout alignment with SCR-005 wireframe
- User impact: Users encounter fields in incorrect order, causing confusion about appointment date selection (range search vs. single date preference)
- Data/security/perf impact: No data integrity, security, or performance implications identified.

## Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Replace From/To date grid with single Preferred date field | Code change | Aligns UI with wireframe single-date preference model |
| Position Preferred date between Preferred provider and Insurance ID | Code change | Matches exact field ordering shown in wireframe |
| Update form error handling to use preferredDate | Code change | Validates single preferred date instead of range |
| Update validation logic for single-date constraint | Code change | Removes range validation; allows single-day searches |
| Add audit checks for field ordering and preferred date presence | Test change | Prevents future field ordering regressions |
| Build + shell audit rerun | Validation | Confirms implementation and parity |

## Expected File Changes
- `app/src/components/booking/SlotSearchForm.tsx`
  - Moved Insurance ID field to position after Preferred provider
  - Replaced From date/To date grid with single Preferred date input (`#slot-preferred-date`)
  - When preferred date is selected, both `fromDate` and `toDate` are set to the same value
  - Updated error type to reference `preferredDate` instead of `fromDate`/`toDate`
- `app/src/pages/booking/SlotSearchPage.tsx`
  - Updated `FormErrors` type to use `preferredDate` field
  - Simplified `validateFilters()` function for single-date validation
  - Updated error mapping from API response to use `preferredDate`
- `tools/frontend/run-booking-shell-audit.mjs`
  - Added `checkPreferredDateFieldOrdering()` function with 3 assertions
  - Validates preferred date field visibility
  - Validates field ordering per wireframe specification
  - Validates preferred date appears before insurance ID

## Validation Evidence
- Frontend build: passed (no TypeScript errors)
- Booking shell audit: passed all 14 checks with 0 failures
- Report: `artifacts/frontend-quality/booking-shell-audit-report.json`
- Audit includes 3 new field-ordering checks, all passing

## Rollback Procedure
1. Revert edits in `SlotSearchForm.tsx`, `SlotSearchPage.tsx`, and `run-booking-shell-audit.mjs`
2. Run `npm run build` to verify rollback compiles
3. Re-run booking shell audit to confirm previous behavior
4. Verify audit report shows 11 checks (prior count before new ordering checks)

## Checklist
- [x] Bug reproduced and root cause identified
- [x] Field ordering issue documented with wireframe reference
- [x] UI restructured with single Preferred date field
- [x] Field positioning corrected (Preferred date before Insurance ID)
- [x] Validation logic updated for single-date constraint
- [x] Error handling updated to reference preferredDate
- [x] Audit checks added for field ordering regression prevention
- [x] Build validation completed (no TS errors)
- [x] Audit validation confirmed (14/14 checks passing)

## Notes
- The backend API still receives fromDate and toDate (both set to the same value for single-day searches)
- This maintains backward compatibility while presenting a single preferred date in the UI
- Field ordering now precisely matches the SCR-005 wireframe: Appointment type → Preferred provider → Preferred date → Insurance ID
