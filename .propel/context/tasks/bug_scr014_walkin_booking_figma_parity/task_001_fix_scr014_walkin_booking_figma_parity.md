# Bug Fix Task - SCR-013 Dashboard Row Action + SCR-016 Confirmation Flow Parity

Mode: Delta update to all major sections

## Bug Report Reference
- Bug ID: bug_scr014_walkin_booking_figma_parity (existing folder retained; task scope updated to SCR-013 dashboard parity)
- Source: User report via plan-bug-resolution prompt arguments
- Local UI URL: http://localhost:5173/staff/dashboard
- Figma/Wireframe Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-013-staff-dashboard.html
- Detail Wireframe Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-016-appointment-detail.html

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major workflow regression impacting staff row actions and appointment-detail confirmation path
- Affected Version: Current workspace head
- Environment: Web frontend (React + TypeScript), Staff route /staff/dashboard

### Steps to Reproduce
1. Start frontend and sign in as Staff.
2. Create a walk-in entry from /staff/walkin-booking and confirm submission.
3. Observe redirect to /staff/dashboard.
4. Compare dashboard content with .propel/context/wireframes/Hi-Fi/wireframe-SCR-013-staff-dashboard.html.
5. Expected:
	 - Four KPI boxes must be visible and structured as cards:
		 - Today's Appointments, 28, across 4 providers
		 - Arrived, 11, checked in
		 - High Risk, 3, flagged patients
		 - Walk-ins, 2, today
	 - After search text field, chips must render in one line:
		 - All, ⚠ High Risk, ● Medium, ✓ Low Risk, ⏳ Waiting, ✅ Arrived, 📋 Intake Pending
	 - Table headers must render as explicit row/column contract:
		 - Time | Patient | Type | Provider | Risk | Status | Intake
	 - A new action button must display for each table row after the Intake column.
	 - Clicking the row-level View button must open the appointment confirmation/detail page flow per SCR-016.
6. Actual:
	 - Dashboard redirects correctly but KPI boxes and full chip set are missing/partial.
	 - Table contract does not consistently match required row/column values from wireframe.
	 - Row-level action button is missing and users cannot navigate from each row into SCR-016 confirmation flow.

**Error Output**:
```text
No runtime exception; defect is a UI/data-contract parity mismatch against SCR-013 wireframe.
```

### Root Cause Analysis
- **File**: app/src/pages/dashboard/StaffDashboardPage.tsx
- **Component**: StaffDashboardPageContent
- **Function**: Dashboard layout composition and table rendering
- **Cause**: View model only partially mapped wireframe contract; KPI card strip and full chip taxonomy were not implemented as required, and the per-row action column was removed in a prior parity edit.

- **File**: app/src/services/staffDashboardApi.ts
- **Component**: mapAppointmentResponse
- **Function**: API-to-UI mapping
- **Cause**: Missing explicit mapping/fallback fields for provider, patient secondary reference, and intake status expected by SCR-013 row schema.

- **File**: app/src/pages/dashboard/staff-dashboard.css
- **Component**: Dashboard styles
- **Function**: Layout and table presentation
- **Cause**: Styles targeted prior table structure and lacked parity-specific card/chip/table-value presentation rules including post-Intake row actions.

- **File**: app/src/pages/staff/AppointmentDetailPage.tsx
- **Component**: AppointmentDetailPage
- **Function**: SCR-016 page flow and check-in confirmation interaction
- **Cause**: SCR-016 exists but is currently disconnected from dashboard row actions because View button navigation was removed from SCR-013 table rows.

Immediate trigger:
- Confirm walk-in redirects to dashboard, but dashboard rendering contract still diverges from wireframe-required values and lacks row-level View action.

Underlying cause:
- Contract drift between SCR-013 and SCR-016 across iterative fixes; parity acceptance criteria were not encoded as integrated row-action plus detail-confirmation tests.

Why not caught earlier:
- Validation focused on redirect and data visibility only, not strict SCR-013 + SCR-016 end-to-end checks asserting row action placement and confirmation interaction.

Git history signal:
- app/src/pages/dashboard/StaffDashboardPage.tsx shows multiple recent commits (f3ea181, 03d22be, 6c65ea7, 6d8eb65, 6e1c436, f47af2a, 187612c, 79d978d, f0d7ccb), indicating a frequent-change surface.
- app/src/pages/dashboard/staff-dashboard.css has repeated modifications (6c65ea7, 79d978d, f0d7ccb), suggesting ongoing parity churn.
- Fix-commit grep did not return explicit fix-tagged commits for this file path (possible generic commit message pattern).

Registry signal:
- .propel/learnings/findings-registry.md not found; fallback applied.

### Impact Assessment
- **Affected Features**: Staff dashboard display contract (SCR-013), post-walk-in visibility, triage/arrival operations
- **User Impact**: Front-desk staff cannot rely on the dashboard to match approved wireframe values, increasing confusion and acceptance failure risk
- **Data Integrity Risk**: No direct persistence corruption identified
- **Security Implications**: None identified

## Fix Overview
Implement strict SCR-013 parity plus SCR-016 flow integration by adding row-level action button after Intake for each table row and wiring View navigation to the appointment detail page where confirmation interaction is available.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| KPI summary cards (4-box strip) | Code change | Required by SCR-013 and explicitly requested by user acceptance criteria |
| Full filter-chip taxonomy in one line | Code change | Ensures visual and interaction parity with wireframe filter contract |
| Table schema/value mapping parity | Code change | Guarantees row/column values align with Time/Patient/Type/Provider/Risk/Status/Intake |
| Row-level View button after Intake | Code change | Required to expose per-row action on dashboard |
| SCR-016 navigation and confirmation interaction | Code change | Ensures clicking View opens appointment-detail confirmation flow |
| Dashboard parity regression tests | Test | Prevents future drift from wireframe contract |

## Fix Dependencies
- SCR-013 wireframe remains source of truth for UI contract.
- Staff appointments API must expose or support fallback mapping for provider and intake values.

## Impacted Components
### Frontend Layer
- app/src/pages/dashboard/StaffDashboardPage.tsx
- app/src/services/staffDashboardApi.ts
- app/src/types/staffDashboard.ts
- app/src/pages/dashboard/staff-dashboard.css
- app/src/pages/staff/AppointmentDetailPage.tsx
- app/src/pages/staff/appointment-detail.css
- app/src/pages/dashboard/StaffDashboardPage.test.tsx (new/extended)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/dashboard/StaffDashboardPage.tsx | Add KPI card section, full chip row, and enforce table header/value order per SCR-013 |
| MODIFY | app/src/services/staffDashboardApi.ts | Map provider/intake/patient reference fields with robust fallbacks |
| MODIFY | app/src/types/staffDashboard.ts | Add typed properties needed for parity rendering |
| MODIFY | app/src/pages/dashboard/staff-dashboard.css | Add card/chip/table styles to match SCR-013 layout contract |
| MODIFY | app/src/pages/dashboard/StaffDashboardPage.tsx | Add per-row View action button after Intake and preserve row data context |
| MODIFY | app/src/pages/staff/AppointmentDetailPage.tsx | Ensure landing view supports SCR-016 confirmation interaction when opened from dashboard row |
| CREATE or MODIFY | app/src/pages/dashboard/StaffDashboardPage.test.tsx | Add regression assertions for KPI boxes, chips, and column header order |
| CREATE or MODIFY | app/src/pages/staff/AppointmentDetailPage.test.tsx | Add assertions for confirmation interaction availability from detail page |

## Implementation Plan
1. Add a 4-card KPI summary section above the search toolbar in StaffDashboardPage.
2. Render search field followed by single-line chip row exactly as required.
3. Normalize table headers and body rendering to Time, Patient, Type, Provider, Risk, Status, Intake.
4. Add a new action button after Intake for every row (View).
5. Wire View click to appointment detail page route and preserve row appointment context.
6. Ensure SCR-016 confirmation interaction is available on landing (check-in confirm modal/action).
7. Update API mapping/fallbacks so each column receives stable values for walk-in-created rows.
8. Align CSS spacing/typography to wireframe semantics for cards/chips/table and row actions.
9. Add/extend tests to verify:
	 - KPI card titles and sublabels exist
	 - Chip labels exist in required set
	 - Header order equals required contract
	 - Every row renders a View action button after Intake
	 - View navigation opens SCR-016 detail page with confirmation interaction available
10. Run focused tests and production build.

## Regression Prevention Strategy
- [ ] Unit/UI test for 4 KPI box titles and subtitles
- [ ] UI test for full filter chip set in single row container
- [ ] UI test for strict table header order and required columns
- [ ] UI test for row-level View button presence after Intake in each row
- [ ] Integration test for View click -> SCR-016 detail page -> confirmation interaction availability

## Rollback Procedure
1. Revert dashboard parity and row-action changes in StaffDashboardPage.tsx, staffDashboardApi.ts, staffDashboard.ts, and staff-dashboard.css.
2. Revert SCR-016 detail interaction changes in AppointmentDetailPage.tsx and appointment-detail.css.
3. Remove new parity and row-action assertions if causing false positives.
4. Re-run dashboard/detail tests and build to confirm prior baseline behavior.

## External References
- .propel/context/wireframes/Hi-Fi/wireframe-SCR-013-staff-dashboard.html
- .propel/context/wireframes/Hi-Fi/wireframe-SCR-016-appointment-detail.html
- React docs (Context7): /reactjs/react.dev (list rendering keys and memoized filtered lists)

## Build Commands
- cd app
- npm.cmd run test -- src/pages/dashboard/StaffDashboardPage.test.tsx
- npm.cmd run test -- src/pages/staff/AppointmentDetailPage.test.tsx
- npm.cmd run build

## Implementation Validation Strategy
- [ ] Dashboard renders four KPI cards with requested labels and value descriptors
- [ ] Search field followed by complete one-line chip set
- [ ] Table headers and values match Time | Patient | Type | Provider | Risk | Status | Intake
- [ ] Each row shows a new View action button after Intake
- [ ] Clicking View opens SCR-016 appointment detail page
- [ ] Confirmation interaction is available in SCR-016 flow after landing
- [ ] Walk-in-created entry appears in dashboard row with mapped values after redirect
- [ ] Tests pass and build succeeds

## Implementation Checklist
- [ ] Add KPI 4-box section per requested content
- [ ] Add full chip taxonomy in one line below search
- [ ] Enforce row/column table contract and value mapping
- [ ] Add row-level View button after Intake for every row
- [ ] Wire View click to SCR-016 detail/confirmation flow
- [ ] Add parity regression tests for SCR-013
- [ ] Add integrated SCR-016 flow regression test
- [ ] Validate manually against wireframe and automated checks

### Quality Assurance Checklist
- [x] Bug ID extraction attempted (existing fallback folder reused)
- [x] Folder structure retained under existing bug folder
- [x] Root cause answered (trigger, underlying cause, why missed)
- [x] Multi-hypothesis triage completed
- [x] Reproduction and impact documented
- [x] Git history triage completed
- [x] Findings registry lookup attempted (file absent)
- [x] Framework research included (Context7 React docs)
- [ ] Regression tests implemented and verified
- [ ] Final fix validation completed in UI