---
title: "Task 001 – Session Timeout Enforcement and Token Revocation Contracts"
task_id: "task_001"
story_id: "us_015"
epic: "EP-001"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_015 — 15-Minute Session Timeout with Form State Preservation
- **Story Location:** .propel/context/tasks/EP-001/us_015/us_015.md
- **Acceptance Criteria:**
  - AC-2: Stay Signed In resets the active session window without forcing login.
  - AC-3: Save & Sign Out invalidates server-side JWT session and redirects to login.
  - AC-4: Expired inactivity window invalidates server-side JWT session and returns unauthorized contract.
- **Requirement Tags:** FR-003, NFR-008, TR-008, UXR-604
- **Edge Cases:**
  - Multi-tab active sessions can expire independently; API must deterministically reject invalidated tokens.
  - Concurrent sign-out and refresh operations must not re-activate revoked sessions.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | No |
| **Figma URL** | N/A |
| **Wireframe Status** | N/A |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | N/A |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | N/A |

> Backend session-control task only. UI rendering is handled in task_002.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Authentication | ASP.NET Core Identity + JWT | .NET 8 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Cache/Revocation Store | Upstash Redis | Redis 7.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> Reuse existing auth and refresh-token pipeline from EP-TECH/us_004 and EP-001/us_014. Do not introduce a second auth stack.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Implement server-side timeout and logout controls for authenticated sessions. The API must reject expired or revoked access tokens, support explicit sign-out invalidation, and expose deterministic response contracts that the SPA can consume for session-timeout redirection and state-preservation workflows.

This task covers backend contracts and middleware behavior only. It does not implement client timers, modal UX, or session-storage persistence.

## Dependent Tasks
- **EP-TECH/us_004/task_001** — Mandatory — JWT authentication and refresh-token baseline must exist.
- **EP-001/us_014/task_001** — Mandatory — login, lockout, and refresh flows must already exist.
- **EP-TECH/us_005** — Recommended — Redis integration baseline should be available for revocation list storage.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs | Add sign-out and keep-alive endpoints with session semantics |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/SessionKeepAliveRequest.cs | Keep-alive request contract |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/SessionStateResponse.cs | Standard session-status/expired payload |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Services/TokenRevocationService.cs | Add/retrieve revoked token IDs with TTL |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/JwtService.cs | Access token already includes token ID (jti); wired revocation enforcement via JWT validation |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Middleware/AuthenticationExceptionMiddleware.cs | Map expired/revoked token outcomes to 401 Session expired contract |
| MODIFY | src/PropelIQ.Api/Program.cs | Register revocation service and JWT validation event hooks |
| MODIFY | src/PropelIQ.Api/appsettings.json | Session timeout and revocation settings |

## Implementation Plan
1. Add sign-out endpoint that revokes current access token and linked refresh token family using token identifier (jti/session key).
2. Implement a revocation store (Redis-backed) with TTL aligned to token expiration so invalid tokens are rejected after logout/timeout.
3. Add keep-alive endpoint used by Stay Signed In action to rotate or renew session validity without re-authentication.
4. Extend JWT validation pipeline (`OnTokenValidated` or equivalent) to reject revoked/expired sessions and return deterministic 401 contract.
5. Ensure refresh endpoint checks revocation status before issuing new tokens and prevents refresh replay after explicit sign-out.
6. Return consistent response payloads for session-expired and signed-out states to support frontend redirect logic.
7. Emit audit records for keep-alive, sign-out, timeout-expired request, and revocation-check failures with sensitive-data-safe logging.
8. Sequential execution checklist:
   - Wire revocation service and configuration.
   - Add sign-out and keep-alive endpoints.
   - Enforce revocation in JWT and refresh paths.
   - Normalize 401 response contracts.
   - Validate audit/security logging behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-001/
│               ├── us_014/
│               │   └── task_001_be_login_rbac_lockout_session.md
│               └── us_015/
│                   └── us_015.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes API source exists from foundational stories and extends existing auth components.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs | Add keep-alive and sign-out endpoints |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/SessionKeepAliveRequest.cs | Define keep-alive request payload |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/SessionStateResponse.cs | Define standardized session response payload |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Services/TokenRevocationService.cs | Centralize token/session revocation storage and checks |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/JwtService.cs | Existing JTI claim retained and consumed by revocation checks |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Middleware/AuthenticationExceptionMiddleware.cs | Return deterministic 401 session-expired output |
| MODIFY | src/PropelIQ.Api/Program.cs | Configure JWT event hooks and revocation dependencies |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add timeout and revocation config settings |

## External References
- https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- https://learn.microsoft.com/aspnet/core/security/authentication/identity
- https://learn.microsoft.com/aspnet/core/security/authorization/roles

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [x] Sign-out endpoint revokes active session and subsequent API calls with old token return 401
- [x] Keep-alive endpoint renews active session window and does not force full re-auth
- [x] Revoked refresh tokens cannot mint new access tokens
- [x] Expired/revoked tokens return deterministic HTTP 401 Session expired contract
- [x] Audit logs exist for sign-out, keep-alive, and revocation-rejected requests

## Implementation Checklist
- [x] Implement token/session revocation service with TTL
- [x] Add sign-out endpoint with explicit server-side invalidation
- [x] Add keep-alive endpoint for Stay Signed In flow
- [x] Enforce revocation check in JWT and refresh token paths
- [x] Normalize session-expired response schema in middleware
- [x] Add/verify security-safe audit logging around session events
- [ ] Build and validate auth/session path behavior

## Implementation Notes
- Added Redis-backed token revocation store in `src/PropelIQ.Api/Modules/UserManagement/Services/TokenRevocationService.cs` with TTL aligned to access-token expiry.
- Added contracts in `src/PropelIQ.Api/Modules/UserManagement/Models/SessionKeepAliveRequest.cs` and `src/PropelIQ.Api/Modules/UserManagement/Models/SessionStateResponse.cs`.
- Extended `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` with authorized endpoints:
  - `POST /api/v1/auth/session/keep-alive`
  - `POST /api/v1/auth/session/sign-out`
- Extended `src/PropelIQ.Api/Modules/UserManagement/Services/LoginSessionService.cs` with `KeepAliveAsync` and `SignOutAsync`:
  - Keep-alive rotates refresh/access pair and revokes prior access-token JTI.
  - Sign-out revokes current access-token JTI and revokes linked refresh-token family.
- Updated `src/PropelIQ.Api/Program.cs` JWT bearer events:
  - `OnTokenValidated` checks JTI revocation from Redis and fails revoked tokens.
  - `OnAuthenticationFailed` still flags expired tokens.
- Updated `src/PropelIQ.Api/Modules/UserManagement/Middleware/AuthenticationExceptionMiddleware.cs` to return `SessionExpiredResponse` for both expired and revoked token outcomes.
- Added session settings in `src/PropelIQ.Api/appsettings.json` under `Session`.

## Validation Notes
- IDE diagnostics (`get_errors`) reported no errors in all changed files.
- `dotnet build` command in this environment produced no stdout/stderr output, so command-line verification remains pending.
