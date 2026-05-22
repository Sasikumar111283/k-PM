# Bug Fix Task - SCR-018 Code Verification Content Contract (Staff Dashboard)

Mode: Delta update to major sections impacted by narrowed requirement

## Bug Report Reference
- Bug ID: bug_scr014_walkin_booking_figma_parity (existing folder retained; task scope narrowed to SCR-018 code verification content)
- Source: User report via plan-bug-resolution prompt arguments
- Local UI URL: http://localhost:5173/staff/code-verification
- Wireframe Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-018-code-verification.html

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX-contract regression in staff code verification content
- Affected Version: Current workspace head
- Environment: Web frontend (React + TypeScript), Staff route /staff/patients/:patientId/code-verification

### Steps to Reproduce
1. Start frontend and sign in as Staff.
2. Open staff dashboard and navigate to Code Verification tab for a patient.
3. Compare visible content with required SCR-018 list supplied by user.
4. Expected: only required details appear, including back link, title, provider block (MC), AI Code Suggestions with ClinicalNLP and review progress, listed suggestion details/actions, session agreement panel, AI attribution panel, advisory statement, and CPT card details.
5. Actual: page includes extra UI elements not in requested list (notice banners and additional chrome), and card metadata formatting does not fully align with required wording.

**Error Output**:
```text
No runtime crash required; defect is strict UI parity mismatch against requested SCR-018 content contract.
```

### Root Cause Analysis
- **File**: app/src/pages/staff/CodeVerificationPage.tsx
- **Component**: CodeVerificationPage
- **Function**: Page composition and conditional state rendering
- **Cause**: Generic resiliency UI (desktop notice, banners, alerts, low-confidence count badge) remained visible, violating strict "only these details" display contract.

- **File**: app/src/components/code-review/TrustFirstCodeSuggestionCard.tsx
- **Component**: TrustFirstCodeSuggestionCard
- **Function**: Suggestion header metadata rendering
- **Cause**: Card rendered extra code-type badge and status/confidence text that did not align with requested copy pattern.

- **File**: app/src/components/code-review/CodeSuggestionActionGroup.tsx
- **Component**: ReviewedStatus
- **Function**: Reviewed metadata text formatting
- **Cause**: Reviewed-by line used generic phrasing and time formatting inconsistent with requested accepted metadata line.

Immediate trigger:
- Staff Code Verification tab shows additional non-requested elements and slight wording/format deviations.

Underlying cause:
- No strict acceptance guardrail enforcing exact content-only contract for SCR-018 parity view.

Why not caught earlier:
- Validation emphasized action workflow correctness over strict content-line parity.

Git history signal:
- Code verification page and related card components are frequent-change UI surfaces; parity drift risk is elevated when trust-first behavior updates occur.

Registry signal:
- .propel/learnings/findings-registry.md not found; fallback applied.

### Impact Assessment
- **Affected Features**: SCR-018 code verification tab under staff dashboard flow
- **User Impact**: Front-desk/provider users see extra or inconsistent details, reducing confidence in sign-off parity
- **Data Integrity Risk**: No persistence/data corruption risk identified
- **Security Implications**: None identified

## Fix Overview
Restrict SCR-018 page and card rendering to the exact requested detail contract, while preserving review actions and existing data fetch flows.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Remove non-requested page chrome | Code change | Enforces strict "only below details" display requirement |
| Add provider meta block (Provider/MC) | Code change | Aligns header content with required list |
| Align suggestion status/confidence copy | Code change | Matches requested wording for pending/accepted/low-confidence lines |
| Align reviewed metadata text/time format | Code change | Matches required accepted metadata display pattern |
| Update parity fallback test assertions | Test | Prevents future drift from requested content contract |

## Fix Dependencies
- SCR-018 wireframe and user-provided detail list remain source of truth.
- Existing clinical code suggestion API contracts remain unchanged.

## Impacted Components
### Frontend Layer
- app/src/pages/staff/CodeVerificationPage.tsx
- app/src/pages/staff/code-verification.css
- app/src/components/code-review/TrustFirstCodeSuggestionCard.tsx
- app/src/components/code-review/TrustFirstCodeSuggestionCard.module.css
- app/src/components/code-review/CodeSuggestionActionGroup.tsx
- app/src/pages/staff/CodeVerificationPage.test.tsx

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Render only requested SCR-018 details and add Provider/MC header block |
| MODIFY | app/src/pages/staff/code-verification.css | Add provider header styles and remove obsolete badge styles |
| MODIFY | app/src/components/code-review/TrustFirstCodeSuggestionCard.tsx | Remove extra code-type chip and align status/confidence labels |
| MODIFY | app/src/components/code-review/TrustFirstCodeSuggestionCard.module.css | Add high-confidence text style and remove unused code-type badge style |
| MODIFY | app/src/components/code-review/CodeSuggestionActionGroup.tsx | Format reviewed metadata text/time to match requested accepted line |
| MODIFY | app/src/pages/staff/CodeVerificationPage.test.tsx | Extend parity assertions for provider and required sidebar sections |

## Implementation Plan
1. Remove non-requested visual blocks from SCR-018 page surface.
2. Add Provider label/avatar metadata in header (`Provider`, `MC`).
3. Preserve AI suggestions list and right-side session/attribution/CPT sections from requested contract.
4. Align per-card status labels and confidence wording with required copy.
5. Align reviewed metadata text for accepted suggestions.
6. Update parity test assertions and run build validation.

## Regression Prevention Strategy
- [ ] UI test for header content: back link, title, provider block, ClinicalNLP, review progress
- [ ] UI test for required suggestion card labels/actions and confidence text
- [ ] UI test for session agreement, AI attribution, advisory line, and CPT section

## Rollback Procedure
1. Revert changes in CodeVerificationPage.tsx, code-verification.css, TrustFirstCodeSuggestionCard.tsx, TrustFirstCodeSuggestionCard.module.css, CodeSuggestionActionGroup.tsx, and CodeVerificationPage.test.tsx.
2. Rebuild frontend and verify prior baseline behavior.

## External References
- .propel/context/wireframes/Hi-Fi/wireframe-SCR-018-code-verification.html
- React docs (Context7): /reactjs/react.dev

## Build Commands
- cd app
- npm.cmd run build

## Implementation Validation Strategy
- [ ] Code verification tab displays only the requested SCR-018 detail set
- [ ] Provider header block (`Provider`, `MC`) is visible in top metadata
- [ ] Suggestion card wording/status lines match required content intent
- [ ] Session agreement and AI attribution panels match required details
- [ ] CPT section matches requested content
- [ ] Build succeeds

## Implementation Checklist
- [ ] Remove non-requested SCR-018 blocks
- [ ] Add Provider/MC header metadata
- [ ] Align card status/confidence/review metadata wording
- [ ] Update parity test assertions
- [ ] Validate build and manual visual parity

### Quality Assurance Checklist
- [x] Bug ID extraction attempted (existing folder reused)
- [x] Folder structure retained under existing bug folder
- [x] Root cause answered (trigger, underlying cause, why missed)
- [x] Multi-hypothesis triage completed
- [x] Reproduction and impact documented
- [x] Git history triage completed
- [x] Findings registry lookup attempted (file absent)
- [x] Framework research included (Context7 React docs)
- [ ] Regression tests implemented and verified
- [ ] Final fix validation completed in UI
