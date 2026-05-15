# Bug Fix Task - My Profile Navigation Item Should Appear Below Documents

## Bug Report Reference
- Bug ID: bug_profile_nav_icon_order
- Source: User-reported issue from plan-bug-resolution prompt arguments

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX/navigation parity defect
- Affected Version: Current workspace frontend
- Environment: Web frontend, patient role sidebar navigation

### Steps to Reproduce
1. Sign in as a patient user.
2. Open the left navigation menu.
3. Inspect the relative order of Documents and My Profile.
4. Expected: My Profile appears below Documents.
5. Actual: My Profile appears before Documents.

**Error Output**:
```text
No runtime exception. Behavior defect caused by static navigation order configuration.
```

### Root Cause Analysis
- File: `app/src/components/navigation/PrimaryNav.tsx:21`
- Component: `PrimaryNav`
- Function: `navItems` array definition used for rendering
- Cause: `patient-profile` is declared before `documents-upload`, and patient-visible items are rendered in source array order after role filtering.

- File: `app/src/components/navigation/PrimaryNav.tsx:87`
- Component: `PrimaryNav`
- Function: `visibleItems` rendering path
- Cause: `visibleItems` uses `filter()` then `map()` without additional ordering rules, so incorrect source order directly produces incorrect UI order.

### Impact Assessment
- Affected Features: Patient sidebar navigation ordering
- User Impact: Navigation does not match expected layout, causing discoverability and consistency issues
- Data Integrity Risk: No
- Security Implications: None

## Fix Overview
Reorder patient navigation entries so Documents is rendered before My Profile, ensuring My Profile appears below Documents in the patient sidebar while preserving all other role-specific navigation behavior.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Reorder `navItems` entries for patient nav | Code change | Source array order controls rendered item sequence |
| Preserve stable item keys and role filters | Code change | Prevent unintended behavior regressions in nav rendering |
| Add regression checks for patient nav order | Test | Ensure Documents remains above My Profile after future changes |

## Fix Dependencies
- `PrimaryNav` role-filter rendering pattern in `app/src/components/navigation/PrimaryNav.tsx`

## Impacted Components
### Frontend
- `app/src/components/navigation/PrimaryNav.tsx` (update patient item declaration order)
- Optional nav unit/integration test file if present in repository

## Expected Changes
| Action | File Path | Description |
|---|---|---|
| MODIFY | `app/src/components/navigation/PrimaryNav.tsx` | Move `documents-upload` to be listed before `patient-profile` for patient-visible order |
| MODIFY | `app/src/**/__tests__/*nav*` (if exists) | Add/extend assertions for patient nav sequence |

## Implementation Plan
1. Reorder `navItems` constants so Documents precedes My Profile.
2. Confirm staff/admin navigation remains unchanged.
3. Add or update test coverage to validate patient nav order.
4. Validate no visual or route regressions in sidebar navigation.

## Regression Prevention Strategy
- [ ] Add test asserting patient nav order includes Documents before My Profile.
- [ ] Add regression check that nav ids/keys remain stable.
- [ ] Add check that staff/admin route order is unaffected.

## Rollback Procedure
1. Revert ordering changes in `PrimaryNav.tsx`.
2. Re-run navigation smoke test for patient/staff/admin roles.
3. Revert related test updates if needed.

## External References
- React list rendering order and stable keys: `/reactjs/react.dev`

## Build Commands
- `npm run build --prefix d:\PropelIQ_CK_AB\app`

## Implementation Validation Strategy
- [ ] Bug no longer reproducible (My Profile appears below Documents).
- [ ] Patient navigation links remain functional.
- [ ] Other roles keep expected sidebar behavior.
- [ ] Frontend diagnostics for touched files are clean.

## Implementation Checklist
- [ ] Reorder patient nav entries in `PrimaryNav.tsx`
- [ ] Validate role-based nav filtering still correct
- [ ] Add/adjust nav order regression test
- [ ] Run frontend validation commands