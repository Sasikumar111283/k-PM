# Bug Fix Task - Profile Fields Not Editable on My Profile

## Bug Report Reference
- Bug ID: bug_profile_fields_not_editable
- Source: Prompt input
- Reported issue: Not able to edit any fields under the My Profile tab.
- Affected screen: /patient/profile

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX degradation for a core patient self-service workflow
- Affected Version: Current workspace snapshot (frontend React/TypeScript)
- Environment: Local dev (Windows), frontend at localhost:5173 and API at localhost:5194/7185

### Steps to Reproduce
1. Sign in as a patient user and open /patient/profile.
2. Attempt to type in First name, Last name, Email, or Phone number.
3. Observe that user edits do not persist in the field state and appear to be overwritten.
4. Expected: Entered field values remain and Save Changes becomes enabled.
5. Actual: Profile values are reloaded repeatedly and local edits are effectively non-editable.

**Error Output**:
```text
Observed runtime behavior indicates repeated GET /api/v1/profile requests during profile page render loop.
Additional logs show session 401 churn from expired tokens, increasing user-visible failure noise.
```

### Root Cause Analysis
- File: app/src/hooks/useProfileFormState.ts
- Component: Profile form state hook consumed by ProfilePage load effect
- Function: replaceWithProfile, setFieldValue, resetToBaseline
- Cause:
  - These mutator functions were recreated on every render.
  - ProfilePage load effect depends on replaceWithProfile.
  - Dependency identity changed every render, retriggering profile reload continuously.
  - Each reload replaced current form values with server values, so typing appeared impossible.

### Impact Assessment
- Affected Features: Patient profile edit flow (all form fields), save interaction state
- User Impact: Patients cannot reliably edit profile details
- Data Integrity Risk: No direct data corruption; high functional failure risk for updates
- Security Implications: No direct vulnerability introduced by this bug

## Fix Overview
Stabilize profile form hook mutator function references with useCallback so ProfilePage load effect no longer loops on every render, preventing repeated form resets while users type.

## Fix Dependencies
- Existing React hook dependency behavior (useEffect/useCallback)
- Existing profile API contract

## Impacted Components
### Frontend (React + TypeScript)
- app/src/hooks/useProfileFormState.ts (updated)
- app/src/pages/profile/ProfilePage.tsx (behavior impacted through existing dependency usage; no code change required)

## Fix Components
| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Memoize form mutator callbacks in profile hook | Code change | Prevent useEffect dependency churn caused by changing function identities |
| Keep reset behavior tied to latest baseline via dependency | Code change | Preserve correct cancel/reset semantics while keeping stable callback references |
| Validate diagnostics for changed file | Validation | Ensure no compile/type regressions from callback refactor |

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/hooks/useProfileFormState.ts | Add useCallback and memoize setFieldValue/replaceWithProfile/resetToBaseline to prevent render-triggered profile reload loop |
| CREATE | app/src/hooks/useProfileFormState.test.tsx | Add regression tests to verify stable callback identities and baseline reset behavior |

> Only concrete file operations are listed.

## Implementation Plan
1. Update useProfileFormState hook to import and use useCallback for mutator functions.
2. Keep baseline-aware reset callback dependency to preserve latest baseline semantics.
3. Run targeted diagnostics on the updated hook file.
4. Validate profile page behavior manually by confirming edits are no longer overwritten.

## Regression Prevention Strategy
- [x] Unit test for stable callback identity and hasChanges behavior in profile form state hook
- [ ] Integration test for /patient/profile editable fields not being reset while typing
- [x] Edge case test for profile baseline reset after local edits

## Rollback Procedure
1. Revert changes in app/src/hooks/useProfileFormState.ts.
2. Re-run frontend diagnostics/build and verify baseline behavior.

## External References
- React docs for useEffect dependency behavior and useCallback memoization.

## Build Commands
- npm --prefix app run build
- npm --prefix app run lint

## Implementation Validation Strategy
- [ ] Bug no longer reproducible on /patient/profile
- [x] No new TypeScript or lint errors in changed files
- [ ] Repeated GET /api/v1/profile loop no longer observed during idle edit screen use

## Implementation Checklist
- [x] Root cause identified with code-level trigger
- [x] Hook callback stabilization implemented
- [x] Changed file diagnostics checked
- [ ] Manual end-to-end validation completed in browser session
- [x] Optional regression tests added
