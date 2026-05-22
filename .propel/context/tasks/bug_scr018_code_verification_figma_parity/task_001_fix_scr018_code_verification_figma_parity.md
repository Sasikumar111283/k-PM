# Bug Fix Task - SCR-017 Patient 360 Content Contract Does Not Match Required Staff View

Mode: Delta update to major sections impacted by narrowed requirement

## Bug Report Reference
- Bug ID: bug_scr018_code_verification_figma_parity (existing folder retained; task scope narrowed to SCR-017 Patient 360 content contract)
- Source: User report via plan-bug-resolution prompt arguments
- Local UI URL: http://localhost:5173/staff/patients/:patientId/360
- Wireframe Reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-017-patient-360.html

## Bug Summary

### Issue Classification
- Priority: High
- Severity: Major UX-contract regression in staff Patient 360 view
- Affected Version: Current workspace head
- Environment: Web frontend (React + TypeScript), Staff route /staff/patients/:patientId/360

### Steps to Reproduce
1. Start frontend and sign in as Staff.
2. Open Patient 360 from staff dashboard flow.
3. Compare visible UI with required detail list provided by user.
4. Expected: only required details are displayed (back, title, code verification entry, provider block, patient identity/insurance/risk strip, AI conflict alert, Vitals/Medications/Diagnoses/Allergies tabs, specified vital rows, and legend).
5. Actual: legacy SCR-017 screen shows additional conflict/dedup/refresh/warning/processing panels and non-required card structures, exceeding required detail contract.

**Error Output**:
```text
No runtime exception; defect is strict UI parity mismatch against required Patient 360 content contract.
```

### Root Cause Analysis
- **File**: app/src/pages/staff/Patient360Page.tsx
- **Component**: Patient360Page
- **Function**: Patient360Content composition
- **Cause**: Page evolved for broad clinical profile tooling and retains multiple operational sections not part of the strict required detail list.

- **File**: app/src/pages/staff/patient-360.css
- **Component**: Patient 360 styling layer
- **Function**: Layout and section styles
- **Cause**: Styles target multi-section dynamic workflow and do not enforce minimal required contract.

Immediate trigger:
- Staff Patient 360 renders operational dashboards instead of detail-only parity view.

Underlying cause:
- No strict acceptance guardrail for "only these details" in Patient 360 tab under staff dashboard flow.

Why not caught earlier:
- Validation focused on data processing/dedup/conflict workflows rather than fixed-content parity constraints.

Git history signal:
- Patient 360 page and context files are high-change surfaces and prone to scope creep in UI composition.

Registry signal:
- .propel/learnings/findings-registry.md not found; fallback applied.

### Impact Assessment
- **Affected Features**: SCR-017 Patient 360 staff tab visual/content contract
- **User Impact**: Staff users see non-required data blocks and diverging copy, reducing confidence in parity sign-off
- **Data Integrity Risk**: No persistence corruption identified
- **Security Implications**: None identified

## Fix Overview
Replace the existing broad Patient 360 composition with a strict detail-only contract view that renders exactly the required sections/labels and vital rows for staff dashboard flow.

### Fix Components
| Fix Component | Type | Rationale |
|---|---|---|
| Replace Patient 360 page composition | Code change | Enforces "only below details" contract exactly |
| Replace Patient 360 styles | Code change | Aligns visual hierarchy to required sections only |
| Add Patient 360 parity test | Test | Prevents reintroduction of non-required labels/sections |

## Fix Dependencies
- Required detail list in user input is source of truth.
- Existing route contract /staff/patients/:patientId/360 remains unchanged.

## Impacted Components
### Frontend Layer
- app/src/pages/staff/Patient360Page.tsx
- app/src/pages/staff/patient-360.css
- app/src/pages/staff/Patient360Page.test.tsx

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Render strict Patient 360 detail-only contract for staff dashboard flow |
| MODIFY | app/src/pages/staff/patient-360.css | Provide focused styles for required sections and vitals rows only |
| CREATE | app/src/pages/staff/Patient360Page.test.tsx | Assert required Patient 360 labels/details are present |

## Implementation Plan
1. Replace existing dynamic Patient 360 composition with detail-contract structure.
2. Keep tab strip labels (Vitals, Medications, Diagnoses, Allergies) and show required Vitals rows.
3. Add required header/provider/patient/risk/AI conflict sections exactly as specified.
4. Add legend text line and ensure responsive rendering.
5. Add parity test to guard required content.
6. Run test/build validation.

## Regression Prevention Strategy
- [ ] UI test for required header/provider/patient summary labels
- [ ] UI test for required tab labels and vitals row values
- [ ] UI test for legend and conflict alert copy

## Rollback Procedure
1. Revert Patient360Page.tsx, patient-360.css, and Patient360Page.test.tsx.
2. Re-run frontend build and verify previous baseline behavior.

## External References
- .propel/context/wireframes/Hi-Fi/wireframe-SCR-017-patient-360.html
- React docs (Context7): /reactjs/react.dev

## Build Commands
- cd app
- npm.cmd run test -- src/pages/staff/Patient360Page.test.tsx
- npm.cmd run build

## Implementation Validation Strategy
- [ ] Patient 360 displays only required details listed by user
- [ ] Non-required legacy sections are absent
- [ ] Tabs and vitals list match required labels/values
- [ ] Build succeeds

## Implementation Checklist
- [ ] Implement strict detail-only Patient 360 page
- [ ] Implement focused Patient 360 styles
- [ ] Add parity regression test
- [ ] Validate with tests and build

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
