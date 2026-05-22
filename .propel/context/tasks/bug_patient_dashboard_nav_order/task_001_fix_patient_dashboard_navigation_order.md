# Bug Fix Task - Patient Dashboard Navigation Order

## Bug Report Reference
- Bug ID: bug_patient_dashboard_nav_order
- Source: User-reported issue via prompt input
- Figma reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Major UX/navigation consistency issue
- **Affected Version**: Current workspace head
- **Environment**: Web frontend (React + TypeScript), patient role sidebar

### Steps to Reproduce
1. Sign in as a patient user.
2. Open any patient route that renders the primary sidebar navigation.
3. Compare the sidebar item labels/order against SCR-005.
4. **Expected**: The patient sidebar shows this order: Dashboard, Book Appointment, My Appointments, Health Intake, Documents, My Profile.
5. **Actual**: Dashboard label differed from wireframe naming and patient-facing label presentation did not align with requested figma sequence semantics.

**Error Output**:
```text
N/A - navigation UI mismatch (no runtime exception)
```

### Root Cause Analysis
- **File**: `app/src/components/navigation/PrimaryNav.tsx:18`
- **Component**: PrimaryNav
- **Function**: `PrimaryNav`
- **Cause**: Patient dashboard menu label was not aligned to requested figma wording (`Dashboard`) and patient nav items lacked wireframe-style icon prefixes.
- **File**: `app/src/components/navigation/PrimaryNav.test.tsx:46`
- **Component**: PrimaryNav test helper
- **Function**: `getNavLabels`
- **Cause**: Test helper selected the first `<span>` within each nav link, which became the icon span after the UI fix, causing order-label assertion mismatch.

### Impact Assessment
- **Affected Features**: Patient sidebar navigation readability and consistency
- **User Impact**: Patient users see non-wireframe navigation wording/order representation
- **Data Integrity Risk**: No
- **Security Implications**: None

## Fix Overview
Align patient sidebar labels and visual ordering to SCR-005 by using `Dashboard` and wireframe-style icons for patient menu entries while preserving existing routes and role gating. Update the navigation test helper to read label spans explicitly.

## Fix Dependencies
- Keep existing patient route paths unchanged.
- Maintain current staff/admin navigation order.

## Impacted Components
### Frontend
- `app/src/components/navigation/PrimaryNav.tsx` - updated patient labels and icon rendering in nav items.
- `app/src/components/navigation/PrimaryNav.test.tsx` - updated label extraction logic and expected patient order assertion.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Rename patient dashboard label, add patient icon metadata, and render icon + explicit label span. |
| MODIFY | app/src/components/navigation/PrimaryNav.test.tsx | Read `.primary-nav-link-label` instead of first span and validate updated patient order. |

## Implementation Plan
1. Update patient navigation item labels/order metadata in `PrimaryNav`.
2. Render patient-only icons for the five non-dashboard items requested.
3. Add a stable label span class for testability.
4. Update unit test helper and expected patient navigation sequence.
5. Run focused unit tests for navigation component.

## Regression Prevention Strategy
- [x] Unit test validates patient nav order and labels.
- [x] Unit test validates staff navigation order unchanged.
- [x] Unit test validates admin navigation order unchanged.
- [x] Unit test validates intake route active-link behavior unchanged.

## Rollback Procedure
1. Revert `PrimaryNav.tsx` patient label/icon changes.
2. Revert test helper selector and patient order assertions in `PrimaryNav.test.tsx`.
3. Re-run focused navigation tests.

## External References
- `.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`

## Build Commands
- `cd app && npm run test -- src/components/navigation/PrimaryNav.test.tsx`

## Implementation Validation Strategy
- [x] Bug no longer reproducible for patient navigation order/labels.
- [x] Focused navigation unit tests pass.
- [ ] Full frontend test suite passes (not executed in this task scope).

## Implementation Checklist
- [x] Align patient dashboard label to `Dashboard`.
- [x] Align patient navigation visual labels with wireframe icon semantics.
- [x] Preserve route targets and role-based visibility.
- [x] Update and pass focused navigation tests.
