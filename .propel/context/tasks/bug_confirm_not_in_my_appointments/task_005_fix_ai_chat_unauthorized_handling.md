# Bug Fix Task - AI Chat Unauthorized (401) Handling

## Bug Report Reference
- Bug ID: `bug_confirm_not_in_my_appointments`
- Source: User console evidence
- Request: `POST /api/v1/intake/{appointmentId}/extract`
- Payload: `{ patientMessages: ["Hi"], conversationId: "conv-..." }`
- Response: `401 Unauthorized` with body `{ "error": "Unauthorized." }`

## Issue Classification
- Priority: High
- Severity: Core intake chat action blocked
- Environment: Local app at `http://localhost:5173`

## Root Cause Analysis
- File: `app/src/services/conversationalIntakeApi.ts`
- Cause: Intake API wrappers returned 401 errors but did not call `notifyUnauthorized()`, unlike other service modules (`bookingApi`, `appointmentDocumentsApi`).
- Result: Expired/invalid sessions were not transitioned through the global unauthorized flow; AI chat appeared broken and kept returning unauthorized responses.
- Additional 500 root cause (trace `0HNLI7LTKQ6KA:00000001`): backend circuit-breaker query failed with `42P01` because relation `ai_pipeline_health_states` did not exist, causing unhandled exception during extract flow.

## Fix Overview
- Add `notifyUnauthorized()` handling for every non-OK 401 response in conversational intake service methods:
  - `extractConversation`
  - `getIntakeSession`
  - `applyIntakeDecisions`
  - `submitIntake`
  - `switchIntakeToManual`
- Harden intake JSON parsing to safely handle non-JSON error bodies (for example proxy/gateway plain text or HTML 401 responses) so unauthorized flow is still triggered.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/services/conversationalIntakeApi.ts` | Trigger global unauthorized handler on 401 so session-expired flow is activated consistently |
| MODIFY | `src/PropelIQ.Api/Modules/AiResilience/Services/AiCircuitBreakerService.cs` | Fail open when `ai_pipeline_health_states` table is missing to avoid 500 on AI intake extract |

## Validation Strategy
- [x] Service updated to call `notifyUnauthorized()` on 401
- [x] Type check passes (`npx tsc --noEmit`)
- [x] Manual validation: when token is expired, app transitions to login/session-expired path instead of silently failing AI chat

## Implementation Checklist
- [x] Import `notifyUnauthorized` in intake service
- [x] Add 401 handling in all intake API methods
- [x] Run compile validation
- [x] Run live browser validation with an expired token scenario

## Validation Evidence
- Runtime: Playwright intercept forced `POST /api/v1/intake/appointment-1/extract` to return `401 Unauthorized`.
- Network log: confirmed extract request returned `401`.
- UX result: app transitioned to login with session-expired message (`/login?reason=session-expired`) and banner text `Session expired. Please sign in again.`
- Hardening validation: when extract endpoint returns `401` with plain-text body (`Unauthorized`), the app still transitions to session-expired login flow.
- Payload validation: request body shape confirmed as `{ patientMessages: ["Hello"], conversationId: "conv-<uuid>" }`.
- 500 evidence: backend log for request id `0HNLI7LTKQ6KA:00000001` shows `Npgsql.PostgresException 42P01` with message `relation "ai_pipeline_health_states" does not exist` during `POST /api/v1/intake/{appointmentId}/extract`.
- Post-fix runtime check: `POST /api/v1/intake/2c61c120-c8af-4dea-9980-9ffb59215bf5/extract` no longer returns 500; in invalid/expired token scenario it returns 401 and triggers session-expired handling.
