# Bug Fix Task - Staff Patient 360° and Code Verification Tabs Not Clickable/Selectable

Mode: New file creation

## Bug Report Reference
- Bug ID: bug_staff_patient_tabs_not_clickable (fallback from issue description)
- Source: User report from plan-bug-resolution prompt arguments
- Input Summary: "Code Verification and Patient 360° tab is not clickable/not selectable."

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major staff navigation workflow regression
- Affected Version: Current workspace head
- Environment: Web frontend (React 18 + react-router-dom 6.24.0), Staff role

### Steps to Reproduce
1. Sign in as Staff.
2. Open left primary navigation.
3. Click Patient 360° or Code Verification.
4. Expected: Each tab navigates to its corresponding route and can be selected as active.
5. Actual: Both tabs resolve to Staff Dashboard route and do not behave as distinct selectable destinations.

Error Output:
```text
No runtime exception. Route wiring causes deterministic incorrect navigation target.
```

### Root Cause Analysis
- File: app/src/components/navigation/PrimaryNav.tsx
- Component: PrimaryNav
- Function: navItems configuration and NavLink rendering
- Immediate Trigger: Both staff nav entries (`staff-patient-360`, `staff-code-verification`) were configured with `path: '/staff/dashboard'`.
- Underlying Cause: Intended routes require patient context (`/staff/patients/:patientId/360` and `/staff/patients/:patientId/code-verification`), but nav path resolution did not derive patientId from current route context.
- Why Not Caught Earlier: Existing tests validated labels/order only and did not assert staff tab href targets.

Multi-hypothesis analysis:
1. CSS disabled/pointer-events issue in sidebar links.
2. Role guard rejects staff user and redirects.
3. Incorrect nav route mapping for Patient 360° and Code Verification.

Hypothesis outcomes:
- Rejected: 1 (no disabled styling/attributes detected for these links).
- Rejected: 2 (staff routes and role guards are valid for staff role).
- Confirmed: 3 (both nav items mapped to dashboard path).

Git history signal:
- Recent fixes touching navigation area were found (`staffdashboard_fix`, `Bug_fix_missingtab`), indicating this area has recurring regressions.

Registry signal:
- `.propel/learnings/findings-registry.md` not present in repository snapshot.

### Impact Assessment
- Affected Features: Staff primary navigation, patient-clinical review flow, code verification flow entry.
- User Impact: Staff cannot directly use navigation tabs as designed; discoverability and workflow continuity are degraded.
- Data Integrity Risk: No.
- Security Implications: None identified.
- Performance Implications: None material; fix is local route computation.

## Fix Overview
Resolve staff tab targets dynamically from current patient-scoped route context. When current route contains a patientId, wire tabs to patient-scoped Patient 360° and Code Verification routes; otherwise keep safe fallback to dashboard.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Dynamic patient-context nav path resolution in PrimaryNav | Code change | Ensure staff tabs point to distinct, correct routes when patient context exists |
| Staff tab href regression test coverage | Test | Prevent future path duplication regressions for patient tabs |
| Focused navigation test execution | Validation | Verify implemented behavior works and no immediate regression in nav suite |

## Fix Dependencies
- app/src/components/navigation/PrimaryNav.tsx
- app/src/components/navigation/PrimaryNav.test.tsx
- Existing staff route declarations in app/src/router/AppRouter.tsx

## Impacted Components
### Frontend Layer
- app/src/components/navigation/PrimaryNav.tsx (modified)
- app/src/components/navigation/PrimaryNav.test.tsx (modified)

## Expected Changes
| Action | File Path | Description |
|---|---|---|
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Derive staff patientId from current path and compute patient-scoped nav destinations |
| MODIFY | app/src/components/navigation/PrimaryNav.test.tsx | Add assertions for patient-scoped href values for staff Patient 360° and Code Verification tabs |

## Implementation Plan
1. Add a patientId extraction helper for staff patient-scoped routes in PrimaryNav.
2. Resolve staff tab paths at render time using current location pathname.
3. Keep dashboard fallback when patient context is unavailable.
4. Add regression test that asserts staff tab hrefs on `/staff/patients/:patientId/360`.
5. Run focused test command and capture pass/fail evidence.

## Regression Prevention Strategy
- [x] Add test for staff Patient 360° href target.
- [x] Add test for staff Code Verification href target.
- [x] Run focused navigation test suite.
- [ ] Add route-transition integration test covering click behavior end-to-end from staff context.

## Rollback Procedure
1. Revert changes in app/src/components/navigation/PrimaryNav.tsx.
2. Revert related assertions in app/src/components/navigation/PrimaryNav.test.tsx.
3. Re-run `npm run test -- src/components/navigation/PrimaryNav.test.tsx` to confirm restored baseline.

## External References
- React Router NavLink active-state patterns (Context7): /remix-run/react-router

## Build Commands
- cd app
- npm.cmd run test -- src/components/navigation/PrimaryNav.test.tsx

## Implementation Validation Strategy
- [x] Staff Patient 360° tab resolves to patient-scoped path when context exists.
- [x] Staff Code Verification tab resolves to patient-scoped path when context exists.
- [x] Focused nav tests pass.
- [ ] Manual staff UI click-through verified in browser.

## Implementation Checklist
- [x] Identify and confirm immediate trigger in nav mapping.
- [x] Implement minimal dynamic routing fix in navigation component.
- [x] Add regression tests for staff tab destination targets.
- [x] Execute focused test validation.
- [x] Run optional full frontend build/lint regression checks.

### Implementation Notes (2026-05-22)
- `npm.cmd run test -- src/components/navigation/PrimaryNav.test.tsx` passed (5/5 tests).
- `npm.cmd run lint` passed.
- `npm.cmd run build` failed due pre-existing unrelated TypeScript errors outside this task scope (intake/context/services/staff pages), not caused by changes in `PrimaryNav` or its test file.

### Quality Assurance Checklist
- [x] Bug ID extraction attempted (fallback used)
- [x] Folder structure uses bug_<short_descriptive_name>
- [x] Root cause answered (trigger, underlying cause, missed detection)
- [x] Edge case analysis documented
- [x] Issue reproduction documented
- [x] Root cause includes concrete code references
- [x] Impact assessment completed
- [x] Priority assigned
- [x] Solution validation includes docs-backed pattern check
- [x] Regression tests defined
- [x] Task executable via execute-task workflow expectations
- [x] Context completeness provided
- [x] Framework research included
- [x] Rollback plan documented