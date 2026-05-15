# Bug Fix Task - Manual Intake Submit Validation Contract

## Bug Report Reference
- Bug ID: `bug_manual_intake_submit_validation`
- Source: User report from Health Intake manual form submit flow

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Core patient intake completion blocked
- **Affected Version**: Current local workspace on May 15, 2026
- **Environment**: Windows, frontend dev server, local ASP.NET Core API

### Steps to Reproduce
1. Sign in as a patient and open the Health Intake manual form.
2. Fill the visible manual form controls, but leave `Current medications` empty or shorter than 5 characters.
3. Click `Submit Intake`.
4. **Expected**: The page blocks submission with clear field-level guidance before the request is sent, or it maps the API validation response back to the `Current medications` field.
5. **Actual**: The request is sent and the API responds with a validation error. The submit action appears broken from the patient perspective.

**Error Output**:
```text
{
  type: "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  title: "One or more validation errors occurred.",
  status: 400,
  errors: {
    Medications: [
      "Current medications are required.",
      "Medications must be at least 5 characters."
    ]
  },
  traceId: "00-cd4548d23fe4e07f449bba159e041fee-031faee196afcefc-00"
}
```

### Root Cause Analysis
- **File**: `app/src/services/manualIntakeApi.ts`
- **Component**: Manual intake API client and manual intake submit UX
- **Function**: `submitManualIntake()`
- **Cause**: The frontend assumes validation failures arrive as `ManualIntakeValidationError[]`, but ASP.NET Core `[ApiController]` can short-circuit invalid requests with a `ValidationProblemDetails` payload whose `errors` property is a field-to-messages dictionary. The user-provided console output proves that this default 400 shape is currently returned for manual intake submit.

### Technical Triage Summary
- Hypothesis 1, submit button wiring failure: rejected. The click reaches the API and produces a structured 400 response.
- Hypothesis 2, backend-only validation failure with otherwise correct error handling: incomplete. The backend does reject `Medications`, but the frontend does not reliably decode that response shape into field-level feedback.
- Hypothesis 3, contract mismatch between API validation payload and frontend error parser: confirmed. `manualIntakeApi.ts` expects `errors?: ManualIntakeValidationError[]`, while the observed payload is `{ errors: { Medications: [...] } }`.
- Secondary UX gap: `ManualIntakeForm.tsx` leaves `medications` as free text with no client-side minimum-length guard, so patients discover the rule only after submit.
- Secondary backend consistency gap: `ManualIntakeController.cs` manually returns `Field = "general"` for model-state failures instead of preserving the field names that ASP.NET Core already tracks.

### Root Cause Analysis Answers
- **Immediate trigger**: The patient submitted manual intake with `medications` missing or shorter than the backend minimum length.
- **Underlying cause**: The frontend and backend do not share a stable validation error contract for manual intake submission.
- **Why this was not caught earlier**: Recent intake work focused on mode switching, AI fallback, and authorization/runtime failures rather than end-to-end manual submit validation with invalid required-field input.

### Impact Assessment
- **Affected Features**: Patient manual intake submission, inline field validation, intake completion flow
- **User Impact**: Patients can reach a dead-end state where submit appears non-functional even though the API is returning actionable validation errors.
- **Data Integrity Risk**: No direct corruption risk, but intake completion is blocked.
- **Security Implications**: None identified

## Fix Overview
Align the manual intake validation contract end to end. Normalize server validation failures into field-addressable errors, teach the frontend to parse both array-based and dictionary-based validation payloads, and add client-side pre-submit validation for required manual fields so patients get immediate guidance before the request is sent.

## Fix Dependencies
- No DB migration required.
- Coordinate frontend and backend changes so the client accepts both the current and the normalized API shape during rollout.

## Fix Strategy

| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Normalize manual intake validation parsing in `manualIntakeApi.ts` | Code change | Convert ASP.NET Core `ValidationProblemDetails.errors` dictionaries into the app's `ManualIntakeValidationError[]` shape |
| Add client-side required-field validation in manual intake submit flow | Code change | Prevent avoidable round-trips and surface `medications` minimum-length errors before submit |
| Preserve field names in `ManualIntakeController.cs` validation responses | Code change | Keep server-side errors field-specific and consistent with the rest of the app |
| Add regression coverage for invalid manual submit | Test | Prevent recurrence of silent or general-only validation handling |

## Impacted Components
### Frontend
- `app/src/services/manualIntakeApi.ts` - update error parsing to accept dictionary-style validation payloads and normalize field keys
- `app/src/pages/intake/ManualIntakePage.tsx` - consume normalized validation errors and short-circuit submit on obvious client-side failures
- `app/src/components/intake/ManualIntakeForm.tsx` - surface required/min-length guidance for manual intake fields, especially `Current medications`

### Backend
- `src/PropelIQ.Api/Modules/Intake/Controllers/ManualIntakeController.cs` - stop collapsing validation failures to `general`; preserve actual field names
- `src/PropelIQ.Api/Modules/Intake/Models/ManualIntakeDto.cs` - keep as validation source of truth unless business rules change

### Test Coverage
- Create focused frontend regression coverage for validation error mapping in the manual intake flow
- Add backend controller/API coverage for manual intake invalid payload responses if no equivalent test exists

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/services/manualIntakeApi.ts` | Normalize `ValidationProblemDetails.errors` dictionaries into `ManualIntakeValidationError[]` |
| MODIFY | `app/src/pages/intake/ManualIntakePage.tsx` | Add pre-submit validation and consume normalized field-level errors |
| MODIFY | `app/src/components/intake/ManualIntakeForm.tsx` | Improve validation messaging and required/min-length guidance for manual fields |
| MODIFY | `src/PropelIQ.Api/Modules/Intake/Controllers/ManualIntakeController.cs` | Return field-aware validation payloads instead of `general`-only errors |
| CREATE | `app/src/components/intake/ManualIntakeForm.test.tsx` | Cover manual submit validation and field error rendering for medications |

> Only list concrete, verifiable file operations. No speculative directory trees.

## Implementation Plan
- Trace the current manual submit failure path from `ManualIntakeForm` to `ManualIntakePage` to `manualIntakeApi.ts` and document the exact runtime payload shape.
- Extend the manual intake API error parser to support both:
  - `errors: ManualIntakeValidationError[]`
  - `errors: Record<string, string[]>`
- Normalize backend field names such as `Medications` to the frontend form keys expected by `mapFieldErrors()`.
- Add client-side validation for required manual intake fields with minimum-length enforcement before the submit request is dispatched.
- Update manual intake UI copy so the patient understands the required input for `Current medications`.
- Refine `ManualIntakeController` model-state handling so invalid requests preserve field-specific errors instead of falling back to `general`.
- Add focused regression tests for invalid manual intake submissions and successful field-level error display.

## Regression Prevention Strategy
- [ ] Frontend unit test for manual submit when `medications` is empty or under 5 characters
- [ ] Frontend unit test for parsing ASP.NET Core `ValidationProblemDetails.errors` dictionaries
- [ ] Backend integration or controller test for invalid manual intake requests preserving `Medications` field errors
- [ ] Edge case test for mixed error shapes during rollout so the UI accepts both normalized array errors and dictionary errors

## Rollback Procedure
1. Revert the manual intake validation parser and controller response normalization changes if field-level validation begins misrouting errors.
2. Validate rollback by submitting a known invalid manual intake payload and confirming the prior error-handling behavior is restored.
3. If client-side validation blocks legitimate submissions, temporarily disable only the new pre-submit guard while keeping server validation intact.

## External References
- ASP.NET Core docs: `[ApiController]` automatically returns validation problem responses and preserves property-name keyed errors via `ValidationProblemDetails`.
- ASP.NET Core docs: `InvalidModelStateResponseFactory` can be used when a custom validation response shape is required.

## Build Commands
- `npm --prefix app run build`
- `dotnet build src/PropelIQ.Api/PropelIQ.Api.csproj -c Release`

## Implementation Validation Strategy
- [ ] Bug is reproducible before the fix with the provided console payload
- [ ] Invalid manual submit shows field-level `medications` guidance instead of a broken-looking submit flow
- [ ] Valid manual submit succeeds end to end
- [ ] Frontend build passes
- [ ] Backend build passes
- [ ] New regression tests pass

## Implementation Checklist
- [ ] Reproduce the 400 validation failure in the manual intake submit flow
- [x] Normalize dictionary-style validation payloads in the frontend API client
- [x] Add client-side validation for required manual fields
- [x] Preserve field names in backend validation responses
- [x] Add regression coverage for manual intake validation handling
- [x] Re-run focused frontend and backend validation
