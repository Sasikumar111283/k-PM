# Bug Fix Task - Patient Dashboard Navigation Order Mismatch

## Bug Report Reference
- Bug ID: bug_profile_nav_icon_order
- Source: User report via plan-bug-resolution prompt arguments
- Input Summary: Order mismatch in patient dashboard navigation
- Figma Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX consistency defect
- Affected Version: Current workspace frontend branch
- Environment: Web frontend, Patient role, local development on Windows

### Steps to Reproduce
1. Sign in as a patient user.
2. Open the primary sidebar navigation.
3. Observe the patient menu item order.
4. Expected: Dashboard, Book Appointment, My Appointments, Health Intake, Documents, My Profile.
5. Actual: Dashboard, My Profile, Book Appointment, My Appointments, Health Intake, Documents.

Error Output:
```text
No runtime exception. This is a deterministic UI ordering defect.
```

### Root Cause Analysis
- File: app/src/components/navigation/PrimaryNav.tsx:21
- Component: PrimaryNav
- Function: navItems static configuration array
- Cause: The patient-profile item is declared before patient booking and documents entries; rendering preserves source order.

- File: app/src/components/navigation/PrimaryNav.tsx:94
- Component: PrimaryNav
- Function: visibleItems mapping pipeline
- Cause: visibleItems is produced with filter() and rendered with map() without any patient-specific sort rule, so incorrect declaration order flows directly to the UI.

Multi-hypothesis analysis:
1. Static array order defect in navItems.
2. Runtime sorting side effect after filtering.
3. CSS visual reordering mismatch.

Resolution of hypotheses:
- Confirmed: Hypothesis 1.
- Rejected: Hypothesis 2 (no sorting logic in render path).
- Rejected: Hypothesis 3 (no CSS order override in this component path).

Why this was not caught earlier:
- No regression test validates exact patient nav sequence.
- Existing checks appear focused on route availability rather than visual order parity with wireframes.

Git history signal:
- Recent fix-tagged commit touching this file: 1 (not a recurring hotspot threshold).

### Impact Assessment
- Affected Features: Patient sidebar navigation and wayfinding.
- User Impact: Reduced predictability and mismatch with designed flow can increase misclicks and onboarding friction.
- Data Integrity Risk: No.
- Security Implications: None.

## Fix Overview
Align patient navigation order with approved wireframes by correcting the source declaration order in PrimaryNav and adding regression coverage to lock the expected sequence.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Reorder patient navItems declarations in PrimaryNav | Code change | Rendered order is driven by source array sequence |
| Add patient nav order regression test | Test | Prevent reintroduction of ordering drift |
| Validate role-scoped visibility for Staff/Admin remains unchanged | Validation | Ensure localized fix with minimal blast radius |

## Fix Dependencies
- app/src/components/navigation/PrimaryNav.tsx
- Existing auth/session and notification providers used by navigation rendering
- Frontend test runner configuration (Vitest)

## Impacted Components
### Frontend Layer
- app/src/components/navigation/PrimaryNav.tsx (update)
- app/src/components/navigation/PrimaryNav.test.tsx (create)

## Expected Changes
| Action | File Path | Description |
|---|---|---|
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Move patient-profile to appear after documents-upload in patient nav sequence |
| CREATE | app/src/components/navigation/PrimaryNav.test.tsx | Add assertion for patient menu order and role-isolation checks |

## Implementation Plan
1. Update the patient items inside navItems to this order:
   Dashboard -> Book Appointment -> My Appointments -> Health Intake -> Documents -> My Profile.
2. Keep IDs, paths, and roles unchanged to avoid route/permission regressions.
3. Add a navigation unit test that renders PrimaryNav for Patient and validates ordered labels.
4. Add test checks that Staff and Admin menus are unaffected.
5. Run frontend tests and lint for touched files.

## Regression Prevention Strategy
- [ ] Unit test asserts exact patient nav order string sequence.
- [ ] Test verifies Documents immediately precedes My Profile for Patient role.
- [ ] Test verifies no unintended ordering changes for Staff/Admin roles.

## Rollback Procedure
1. Revert PrimaryNav ordering edit in app/src/components/navigation/PrimaryNav.tsx.
2. Re-run patient navigation smoke test to confirm prior behavior restored.
3. Revert related nav-order test file if rollback is permanent.

## External References
- React list rendering and keys guidance (Context7): /reactjs/react.dev
- Relevant guidance used: array map order is preserved by render pipeline, and stable keys should be maintained for list identity.

## Build Commands
- npm run test --prefix app
- npm run lint --prefix app
- npm run build --prefix app

## Implementation Validation Strategy
- [ ] Bug no longer reproducible in patient sidebar.
- [ ] Order matches Figma wireframes for SCR-005 and related patient screens.
- [ ] Existing navigation links route correctly.
- [ ] Frontend test and build commands pass.

## Implementation Checklist
- [ ] Update patient item order in PrimaryNav navItems
- [ ] Add regression test for patient nav order
- [ ] Validate non-patient menus remain unchanged
- [ ] Execute frontend validation commands and record outcomes
