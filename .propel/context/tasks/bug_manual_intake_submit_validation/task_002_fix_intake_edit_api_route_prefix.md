# Bug Fix Task - Intake Edit API Route Prefix Mismatch

## Bug Report Reference
- Bug ID: `bug_manual_intake_submit_validation`
- Source: User console/network report after manual intake submit and update flow

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Core follow-up edit action fails after successful submit
- **Affected Version**: Current local workspace on May 15, 2026
- **Environment**: Windows, Vite dev server (`http://localhost:5173`), local ASP.NET Core API

### Steps to Reproduce
1. Open manual health intake and submit valid data.
2. Observe button state transitions from `Submit Intake` to `Update Intake`.
3. Click `Update Intake`.
4. **Expected**: `PUT /api/v1/intake-edit/{appointmentId}` succeeds and updates the intake.
5. **Actual**: frontend calls `PUT /v1/intake-edit/{appointmentId}` and receives `404 Not Found`.

**Error Output**:
```text
Request URL: http://localhost:5173/v1/intake-edit/2c61c120-c8af-4dea-9980-9ffb59215bf5
Request Method: PUT
Status Code: 404 Not Found
Payload: { vitals: null, medicalHistory: "Hypertension", medications: "General", allergies: "Penicillin; Other: General" }
```

### Root Cause Analysis
- **File**: `app/src/services/intakeEditApi.ts`
- **Component**: Intake edit API client
- **Function**: `loadIntakeForEdit()`, `saveIntakeEdit()`
- **Cause**: URL paths are built as `/v1/intake-edit/...` instead of `/api/v1/intake-edit/...`.

### Technical Triage Summary
- Hypothesis 1: backend `IntakeEditController` route missing or wrong.
  - Rejected: controller route is `[Route("api/v1/intake-edit/{appointmentId:guid}")]`.
- Hypothesis 2: Vite proxy misconfigured globally.
  - Rejected: proxy exists but only for `/api` path prefix.
- Hypothesis 3: frontend intake-edit client bypasses proxy due to missing `/api` prefix.
  - Confirmed: `intakeEditApi.ts` calls `/v1/intake-edit/...`, so requests never match Vite `/api` proxy rule and stay on frontend origin (`:5173`), causing 404.

### Root Cause Analysis Answers
- **Immediate trigger**: Clicking `Update Intake` sends PUT to `/v1/intake-edit/...`.
- **Underlying cause**: Frontend API route construction for intake-edit endpoints is inconsistent with backend route and proxy prefix conventions.
- **Why not caught earlier**: Prior validation focused on manual submit contract and field validation; the edit API path was not part of that regression scope.

### Impact Assessment
- **Affected Features**: Post-submit intake editing (`Update Intake`) and edit-mode load path
- **User Impact**: Users can submit once but cannot update intake afterward in dev and proxied environments.
- **Data Integrity Risk**: Medium (no corruption, but edits are blocked and stale data persists)
- **Security Implications**: None identified

## Fix Overview
Align intake-edit client URLs with backend routes and Vite proxy conventions by using `/api/v1/intake-edit/...` for both load and update calls. Add targeted regression tests to prevent route-prefix drift.

## Fix Dependencies
- Existing backend route contract in `IntakeEditController` (`/api/v1/intake-edit/{appointmentId}`)
- Existing Vite proxy contract in `vite.config.ts` (`/api` prefix)

## Fix Strategy

| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Correct intake-edit API path prefix in frontend service | Code change | Ensures requests hit backend via Vite `/api` proxy and match controller route |
| Add focused service-level tests for intake-edit URLs | Test | Prevents future regression where `/api` prefix is accidentally removed |
| Add manual flow validation step in task checklist | Validation | Confirms submit->update sequence works end-to-end |

## Impacted Components
### Frontend
- `app/src/services/intakeEditApi.ts` (modify)
- `app/src/services/intakeEditApi.test.ts` (create)

### Backend
- `src/PropelIQ.Api/Modules/Intake/Controllers/IntakeEditController.cs` (no code change required; contract reference)

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/services/intakeEditApi.ts` | Change `/v1/intake-edit/...` to `/api/v1/intake-edit/...` in GET and PUT |
| CREATE | `app/src/services/intakeEditApi.test.ts` | Validate request URL generation and error handling for intake edit routes |
| MODIFY | `app/src/pages/intake/ManualIntakePage.test.tsx` | Add assertion that update path uses working service calls (if needed) |

> Only list concrete, verifiable file operations. No speculative directory trees.

## Implementation Plan
1. Update `loadIntakeForEdit()` and `saveIntakeEdit()` route paths to use `/api/v1/intake-edit/${appointmentId}`.
2. Add service-level tests to assert calls include `/api/v1/intake-edit/` prefix.
3. Run targeted frontend tests for manual intake and intake-edit services.
4. Verify manual flow in browser:
   - submit valid intake
   - click `Update Intake`
   - confirm no 404 and successful response from backend endpoint.

## Regression Prevention Strategy
- [ ] Unit test: `loadIntakeForEdit` uses `/api/v1/intake-edit/{appointmentId}`
- [ ] Unit test: `saveIntakeEdit` uses `/api/v1/intake-edit/{appointmentId}`
- [ ] Flow check: submit then update succeeds without 404
- [ ] Edge check: load/edit still handles network errors gracefully

## Rollback Procedure
1. Revert `intakeEditApi.ts` path changes if unintended routing regressions appear.
2. Validate rollback by reproducing current behavior and confirming baseline state.
3. Re-apply fix with targeted tests before reattempting release.

## External References
- Vite server proxy docs (`server.proxy`): only matching prefixes are proxied; non-matching paths remain on frontend origin.

## Build Commands
- `npm --prefix app run test -- src/services/intakeEditApi.test.ts`
- `npm --prefix app run test -- src/pages/intake/ManualIntakePage.test.tsx`
- `npm --prefix app run build`

## Implementation Validation Strategy
- [x] Reproduce current 404 on update before fix
- [x] Confirm intake-edit routes hit `/api/v1/...` after fix
- [ ] Confirm update returns success and UI stays in edit mode
- [ ] Frontend tests pass
- [ ] Frontend build passes

## Implementation Checklist
- [x] Reproduce and capture update 404 request path
- [x] Fix intake-edit API route prefix in service
- [x] Add/extend intake-edit service tests
- [ ] Validate submit->update flow end-to-end
- [ ] Re-run focused tests and frontend build
