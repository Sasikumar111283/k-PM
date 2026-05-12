---
title: "Task 001 - Fix auth form field borders and token resolution"
task_id: "task_001"
bug_id: "bug_auth_form_field_borders"
layer: "Frontend"
status: "Planned"
estimated_effort_hours: 4
created: "2026-05-12"
---

Fix Components (required pre-task strategy enumeration):
| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Normalize form control selectors for input/select/textarea | Code change | Ensures all auth controls receive a consistent visible border style |
| Add explicit Remember me checkbox border styling | Code change | Native checkbox rendering varied by browser and hid border in current theme |
| Correct auth style token usage | Code change | Invalid token alias resolution prevented expected border colors from applying |
| Add regression checks for auth control borders | Test | Prevents recurrence of border visibility regressions |

# Bug Fix Task - BUG_AUTH_FORM_FIELD_BORDERS

## Bug Report Reference
- Bug ID: N/A (fallback slug: bug_auth_form_field_borders)
- Source: User-reported UI regression in auth forms

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Major UX degradation on core auth workflow
- **Affected Version**: Local branch state before 2026-05-12 auth.css fix
- **Environment**: Windows, React + Vite frontend, modern Chromium browser

### Steps to Reproduce
1. Start frontend and open login/register screens.
2. Inspect text inputs, select controls, and textarea on auth pages.
3. **Expected**: All form controls show clear, consistent borders in default and focus states.
4. **Actual**: Borders were inconsistent or appeared missing; checkbox border was hard to see.

**Error Output**:
```text
No runtime exception; visual regression caused by CSS selector/token resolution issues.
```

### Root Cause Analysis
- **File**: `app/src/pages/auth/auth.css:81`
- **Component**: Auth page stylesheet
- **Function**: Form control styling cascade
- **Cause**: Incomplete control selector coverage and invalid token alias resolution caused border styles to fail or render with insufficient contrast.

**Root-cause answers**:
- Immediate trigger: Form controls relied on inconsistent selectors/token references.
- Underlying cause: Style token alias misuse and non-unified control border rules in auth stylesheet.
- Why not caught earlier: No explicit UI regression checks for border visibility across input/select/textarea and checkbox states.

### Multi-Hypothesis Triage (evaluated)
1. Browser default stylesheet override removed custom borders.
2. Auth-specific selector specificity conflict suppressed border declarations.
3. Token alias resolution failure produced invalid border color values.

Result: Hypotheses 2 and 3 were confirmed; hypothesis 1 was not primary.

### Impact Assessment
- **Affected Features**: Login, register, and related auth form interactions
- **User Impact**: Reduced form affordance/clarity, weaker perceived quality and usability
- **Data Integrity Risk**: No
- **Security Implications**: Low direct risk; indirect risk via poorer input-state visibility

## Fix Overview
Apply a consolidated form-control border rule for auth controls, include explicit checkbox styling, and use valid semantic tokens so borders render consistently in default and focus states.

## Fix Dependencies
- Existing auth stylesheet token definitions must remain compatible with app-wide theme variables.
- Frontend build/lint pipeline available in `app` workspace.

## Impacted Components
### Frontend
- `app/src/pages/auth/auth.css` (updated)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/auth/auth.css | Standardize borders for input/select/textarea, add textarea support, add checkbox border styling, and correct token usage |

> Only concrete file operations are listed.

## Implementation Plan
1. Keep shared border/focus rules for `.form-group input`, `.form-group select`, and `.form-group textarea`.
2. Ensure textarea has explicit height/padding behavior while inheriting shared border visibility.
3. Keep `.remember-me input` explicit border/background to avoid browser-theme ambiguity.
4. Verify token references are valid and non-self-referential.
5. Validate visual output on login/register views.
6. Record regression checks in UI quality gate execution.

## Regression Prevention Strategy
- [ ] Unit test for auth form rendering class coverage (if CSS-module/class test harness is available)
- [ ] Integration test for login/register border visibility snapshot
- [ ] Edge case test for checkbox border rendering under high-contrast and focus-visible state

## Rollback Procedure
1. Revert `app/src/pages/auth/auth.css` to previous commit state.
2. Re-run frontend smoke check to confirm baseline behavior.
3. Re-apply fix patch with only validated selector/token changes.

## External References
- https://developer.mozilla.org/en-US/docs/Web/CSS/border
- https://developer.mozilla.org/en-US/docs/Web/CSS/:focus-visible
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm run lint
npm run build
```

## Implementation Validation Strategy
- [x] Bug no longer reproducible on login fields (borders visible)
- [x] Checkbox border visible in Remember me control
- [x] Updated auth stylesheet has no CSS syntax errors
- [ ] All existing frontend tests pass
- [ ] New regression checks added/executed (if test harness available)

## Implementation Checklist
- [x] Triage completed with root-cause confirmation
- [x] Shared form border rules applied to input/select/textarea
- [x] Checkbox border style made explicit
- [x] Token resolution issues corrected in auth stylesheet
- [x] Manual validation completed for login/register form borders
- [ ] Automated regression coverage added for UI border visibility
