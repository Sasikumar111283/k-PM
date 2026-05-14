# Bug Fix Task - Book Appointment Page Discovery

## Bug Report Reference
- Bug ID: bug_book_appointment_page
- Source: User report with SCR-005 wireframe at `.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`
- Mode: New file creation

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Major UX degradation
- **Affected Version**: Current local workspace state on May 13, 2026
- **Environment**: Windows, Vite frontend, authenticated patient/admin patient-view flows

### Steps to Reproduce
1. Sign in and open the patient experience.
2. Try to locate the SCR-005 page shown in the Figma wireframe as "Book an Appointment".
3. Compare the patient navigation, dashboard CTA, and booking page header to the wireframe.
4. **Expected**: The booking entry points and page should be clearly discoverable as "Book an Appointment" and visually read like SCR-005, including a clear stepper, left-right booking layout, and footer actions.
5. **Actual**: The route existed, but the UI surfaced mixed labels such as "Book Appointment" and "Find appointment slots," and the page shell was a simpler stacked form/results layout that did not resemble the attached wireframe.

**Error Output**:
```text
No runtime exception. The failure mode was UI discoverability and wireframe drift.
```

### Root Cause Analysis
- **File**: `app/src/components/navigation/PrimaryNav.tsx:28`
- **Component**: Patient primary navigation
- **Function**: `PrimaryNav`
- **Cause**: The patient booking nav item used the label "Book Appointment" instead of the SCR-005 name "Book an Appointment."

- **File**: `app/src/pages/dashboard/PatientDashboardPage.tsx:90`
- **Component**: Patient dashboard hero CTA
- **Function**: `PatientDashboardPage`
- **Cause**: The dashboard entry point used the same shortened wording, so the main patient launch path also drifted from the wireframe.

- **File**: `app/src/pages/booking/SlotSearchPage.tsx:321`
- **Component**: Slot search page
- **Function**: `SlotSearchPage`
- **Cause**: The booking screen header was implemented as "Find appointment slots" rather than the Figma page title "Book an Appointment," which made the existing route appear to be a different screen.

- **File**: `app/src/pages/booking/SlotSearchPage.tsx`
- **Component**: Slot search page shell
- **Function**: `SlotSearchPage`
- **Cause**: The page layout was implemented as a single stacked flow without the wireframe's explicit multi-step progress indicator, two-column composition, pre-search results panel, or footer action row, so the screen did not visually map to SCR-005 even though the route worked.

- **Why it was not caught earlier**: Prior validation centered on route protection and booking behavior, not on copy parity and shell-level discoverability against the SCR-005 wireframe.

### Impact Assessment
- **Affected Features**: Patient navigation, patient dashboard booking CTA, slot-search page recognition, booking page visual parity with SCR-005
- **User Impact**: People can miss the intended booking page or assume it has not been implemented
- **Data Integrity Risk**: No
- **Security Implications**: None identified

## Fix Overview
Align the patient-facing booking terminology and the slot-search page shell with the SCR-005 wireframe so the existing route is clearly recognizable as the "Book an Appointment" page. Keep the functional booking flow unchanged.

## Fix Components
| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Rename patient nav item | Code change | Makes the left navigation match the wireframe label |
| Rename dashboard booking CTA | Code change | Makes the primary patient entry point discoverable |
| Rename slot-search page header | Code change | Makes the route visually match SCR-005 |
| Add form/results section headings | Code change | Makes the page structure read like the booking wireframe |
| Add stepper and two-column page shell | Code change | Brings the booking page layout closer to the Figma structure |
| Add footer cancel/review actions | Code change | Mirrors SCR-005 navigation affordances without changing booking logic |
| Frontend build validation | Validation | Confirms the UI changes compile cleanly |

## Fix Dependencies
- Existing patient route `/patient/appointments/slots`
- Existing booking components `SlotSearchForm` and `SlotResultsGrid`

## Impacted Components
### Frontend
- `app/src/components/navigation/PrimaryNav.tsx` - updated
- `app/src/pages/dashboard/PatientDashboardPage.tsx` - updated
- `app/src/pages/booking/SlotSearchPage.tsx` - updated
- `app/src/components/booking/SlotSearchForm.tsx` - updated
- `app/src/components/booking/SlotResultsGrid.tsx` - updated
- `app/src/components/booking/slot-search.css` - updated

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `d:\PropelIQ_CK_AB\app\src\components\navigation\PrimaryNav.tsx` | Rename patient booking nav item to "Book an Appointment" |
| MODIFY | `d:\PropelIQ_CK_AB\app\src\pages\dashboard\PatientDashboardPage.tsx` | Rename hero CTA to "Book an Appointment" |
| MODIFY | `d:\PropelIQ_CK_AB\app\src\pages\booking\SlotSearchPage.tsx` | Rename booking page heading, add stepper, two-column layout, pre-search placeholder, and footer actions |
| MODIFY | `d:\PropelIQ_CK_AB\app\src\components\booking\SlotSearchForm.tsx` | Add "Appointment details" section header and clearer search CTA |
| MODIFY | `d:\PropelIQ_CK_AB\app\src\components\booking\SlotResultsGrid.tsx` | Add "Available appointment times" heading and helper copy |
| MODIFY | `d:\PropelIQ_CK_AB\app\src\components\booking\slot-search.css` | Style the booking section headers, stepper, two-column shell, and footer actions |

## Implementation Plan
- Update patient-facing booking labels to the wireframe wording.
- Update the slot-search page title and step copy to match SCR-005 intent.
- Add section headings for the booking form and slot results to improve recognizability.
- Reshape the slot-search page shell to a stepper plus two-column layout with a placeholder results card before search.
- Add footer actions so cancel and continue controls map more closely to SCR-005.
- Run a frontend build to validate the changes.

## Regression Prevention Strategy
- [ ] Add a component test that checks the patient nav exposes "Book an Appointment"
- [ ] Add a page-level test that checks the slot-search screen renders the SCR-005 heading
- [ ] Add a navigation regression test covering the patient dashboard CTA to slot-search route

## Rollback Procedure
1. Revert the booking copy, page-shell, and section-heading changes in the six modified frontend files.
2. Re-run `npm.cmd run build` in `app/` to confirm the previous state restores cleanly.

## External References
- SCR-005 wireframe: `.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`
- React UI conventions from `react-development-standards`
- TypeScript consistency rules from `typescript-styleguide`
- Accessibility checks from `web-accessibility-standards`

## Build Commands
- `Set-Location d:\PropelIQ_CK_AB\app; npm.cmd run build`

## Implementation Validation Strategy
- [x] Bug no longer reproducible from navigation, page-title, and high-level shell mismatch
- [x] Frontend build passes
- [ ] Add automated regression tests in a follow-up change if required

## Implementation Checklist
- [x] Update patient navigation label
- [x] Update patient dashboard booking CTA label
- [x] Update slot-search page title and step copy
- [x] Add booking section headings for form and results
- [x] Add stepper, two-column layout, pre-search placeholder, and footer actions
- [x] Validate with frontend production build
