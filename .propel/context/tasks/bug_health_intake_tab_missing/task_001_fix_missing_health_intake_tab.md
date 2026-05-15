# Bug Fix Task - Health Intake Tab Missing From Patient Access Sidebar

## Bug Report Reference
- Bug ID: bug_health_intake_tab_missing
- Source: User report with wireframe reference
- Design Reference: `d:\PropelIQ_CK_AB\.propel\context\wireframes\Hi-Fi\wireframe-SCR-008-intake-ai-chat.html`

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major navigation discoverability regression
- Affected Version: Current frontend workspace state
- Environment: Patient role, web sidebar navigation

### Steps to Reproduce
1. Sign in as a patient user.
2. Open the left sidebar navigation.
3. Compare items with SCR-008 wireframe navigation map.
4. Expected: Sidebar includes `Health Intake` tab between `My Appointments` and `Documents`.
5. Actual: `Health Intake` tab is missing from patient navigation.

**Error Output**:
```text
No runtime error; missing navigation item caused by configuration mismatch.
```

### Root Cause Analysis
- File: `app/src/components/navigation/PrimaryNav.tsx:14`
- Component: `PrimaryNav`
- Function: `navItems` static configuration
- Cause: No patient nav entry exists for `Health Intake`, so the rendered sidebar cannot show it.

- File: `app/src/components/navigation/PrimaryNav.tsx:95`
- Component: `PrimaryNav`
- Function: `visibleItems` render path (`filter` + `map`)
- Cause: Rendering preserves source list membership/order; absent config entry guarantees tab absence.

- File: `app/src/router/AppRouter.tsx:180`
- Component: `AppRouter`
- Function: route declarations
- Cause: Intake routes exist (`/patient/intake/:appointmentId` and manual variant), but route availability is not reflected in sidebar discoverability.

### Impact Assessment
- Affected Features: Patient sidebar navigation and intake workflow discoverability
- User Impact: Patients cannot easily discover intake workflow from primary navigation as designed
- Data Integrity Risk: No
- Security Implications: None

## Fix Overview
Add a patient-facing `Health Intake` navigation entry in `PrimaryNav` aligned to the SCR-008 design, and ensure route strategy allows the tab to open an appropriate intake landing/target path without breaking existing appointment-scoped intake flows.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Add `Health Intake` patient nav item | Code change | Missing config entry is the direct trigger of the defect |
| Align item ordering with SCR-008 | Code change | Wireframe requires placement between `My Appointments` and `Documents` |
| Define safe target route strategy for intake tab | Code change | Existing intake routes are appointment-scoped and need deterministic nav behavior |
| Add regression coverage for patient sidebar items | Test | Prevent future nav-to-route drift regressions |

## Fix Dependencies
- `PrimaryNav` role-based rendering behavior in `app/src/components/navigation/PrimaryNav.tsx`
- Existing intake routes in `app/src/router/AppRouter.tsx`
- SCR-008 wireframe navigation definition

## Impacted Components
### Frontend
- `app/src/components/navigation/PrimaryNav.tsx` (add and order `Health Intake` item)
- `app/src/router/AppRouter.tsx` (if a stable intake landing route is required)
- Optional navigation test file(s) for sidebar rendering assertions

## Expected Changes
| Action | File Path | Description |
|---|---|---|
| MODIFY | `app/src/components/navigation/PrimaryNav.tsx` | Add `Health Intake` patient nav item and place it between `My Appointments` and `Documents` |
| MODIFY | `app/src/router/AppRouter.tsx` (optional) | Add/adjust intake landing route if needed for direct nav tab behavior |
| MODIFY | `app/src/**/__tests__/*nav*` (if present) | Add assertions verifying patient sidebar includes `Health Intake` in expected order |

## Implementation Plan
1. Add `Health Intake` item to patient nav config.
2. Set tab order to match SCR-008 sidebar map.
3. Confirm target path strategy (existing parameterized route or dedicated landing route).
4. Verify no regressions for patient/staff/admin nav items.
5. Add/update tests for patient nav sequence and visibility.

## Regression Prevention Strategy
- [ ] Add assertion that patient sidebar includes `Health Intake`.
- [ ] Add assertion that `Health Intake` appears between `My Appointments` and `Documents`.
- [ ] Add assertion that non-patient roles are unaffected.

## Rollback Procedure
1. Revert nav item and route changes related to `Health Intake`.
2. Re-run sidebar smoke checks for all roles.
3. Revert related tests if rollback is confirmed.

## External References
- React list rendering behavior from mapped configuration arrays: `/reactjs/react.dev`
- Design source: `d:\PropelIQ_CK_AB\.propel\context\wireframes\Hi-Fi\wireframe-SCR-008-intake-ai-chat.html`

## Build Commands
- `npm run build --prefix d:\PropelIQ_CK_AB\app`

## Implementation Validation Strategy
- [ ] `Health Intake` appears in patient sidebar.
- [ ] Position matches SCR-008 (`My Appointments` -> `Health Intake` -> `Documents`).
- [ ] Clicking `Health Intake` opens valid intake workflow target.
- [ ] Existing sidebar items and routes remain functional.
- [ ] Frontend diagnostics/build for touched files are clean.

## Implementation Notes
- Added `patient-health-intake` item in `app/src/components/navigation/PrimaryNav.tsx` with path `/patient/intake`.
- Placed `Health Intake` entry between `My Appointments` and `Documents` to align with SCR-008 order.
- Added route `path="/patient/intake"` in `app/src/router/AppRouter.tsx` that redirects to `/patient/appointments` for deterministic, appointment-scoped intake entry.

### Validation Evidence
- `get_errors` reports no diagnostics for:
	- `app/src/components/navigation/PrimaryNav.tsx`
	- `app/src/router/AppRouter.tsx`
- Frontend build command executed:
	- `& "C:\Program Files\nodejs\npm.cmd" --prefix d:\PropelIQ_CK_AB\app run build`
	- Result: failed due pre-existing unrelated TypeScript errors in other modules.

## Implementation Checklist
- [x] Add missing `Health Intake` sidebar nav item for patient role
- [x] Ensure sidebar order matches SCR-008 design
- [x] Confirm routing behavior for direct Health Intake navigation
- [ ] Add/adjust regression test coverage for sidebar order
- [ ] Validate build and runtime navigation behavior