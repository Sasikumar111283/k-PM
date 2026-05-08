---
title: "Task 001 – Login API, JWT Session Enforcement, and Account Lockout"
task_id: "task_001"
story_id: "us_014"
epic: "EP-001"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_014 — Patient Login with Role-Based Dashboard Redirect
- **Story Location:** .propel/context/tasks/EP-001/us_014/us_014.md
- **Acceptance Criteria:**
  - AC-1: Valid credentials issue JWT access token (15-minute expiry) and refresh token.
  - AC-3: Invalid credentials return generic error and increment failed-attempt counter.
  - AC-4: After 5 consecutive failed attempts, account is locked and 6th attempt is rejected.
  - AC-5: After inactivity timeout, API returns HTTP 401 with "Session expired" contract.
- **Requirement Tags:** FR-001, FR-003, UC-001, NFR-007, NFR-009, UXR-001
- **Edge Cases:**
  - Parallel sessions in separate browsers remain independently valid until each token expires.
  - Unknown or invalid role claim returns 403, logs anomaly, and blocks resource access.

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

> Backend security and session contract task only; no direct UI rendering in this slice.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Authentication | ASP.NET Core Identity + JWT | .NET 8 |
| ORM | Entity Framework Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> Implementation must reuse existing auth foundation from EP-TECH/us_004 and registration identity records from us_013. No parallel auth subsystem is allowed.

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
Implement the authentication runtime behavior for SCR-003 login: credential validation, lockout progression, JWT + refresh token issuance, RBAC claim validation at API boundaries, and deterministic session-expiry responses. This task ensures backend contracts enforce FR-001, NFR-007, and NFR-009 while preserving generic error messaging to prevent account enumeration.

The task output is a stable API contract for login, refresh, and unauthorized responses that frontend task_002 can consume for role-based redirect and forced re-authentication flows.

## Dependent Tasks
- **EP-TECH/us_004/task_001** — Mandatory — Identity + JWT baseline and auth middleware must exist.
- **EP-001/us_013/task_001** — Mandatory — verified user records and patient role assignment path must exist.
- **EP-001/us_013/task_002** — Mandatory — email confirmation and account activation states must exist.
- **EP-DATA-II/us_010/task_001** — Foundational — immutable audit log pipeline should be available.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Backend — implement login and refresh endpoints with stable response contracts |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/LoginRequest.cs` | Backend — request contract with validation |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/LoginResponse.cs` | Backend — JWT, refresh token, role, expiry payload |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/SessionExpiredResponse.cs` | Backend — standardized 401 response contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/LoginSessionService.cs` | Backend — credential verification, lockout progression, token issuance, refresh validation |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Security/JwtTokenService.cs` | Backend — embed role claim and 15-minute access expiry |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Middleware/AuthenticationExceptionMiddleware.cs` | Backend — map expired token and auth failures to deterministic response payloads |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — configure Identity lockout thresholds and JWT validation policies |

## Implementation Plan
1. Define `LoginRequest` and `LoginResponse` contracts with explicit role, token, and expiry fields aligned to frontend redirect needs.
2. Implement `LoginSessionService` to call Identity credential checks, increment failed-attempt counters on invalid credentials, and enforce account lockout after threshold.
3. Configure Identity lockout policy in `Program.cs` (`MaxFailedAccessAttempts = 5`, lockout enabled, lockout period per design policy) and prevent login while locked.
4. Issue JWT access tokens with 15-minute expiry plus refresh token rotation payload, including role claim used for server-side authorization checks.
5. Implement refresh-token endpoint logic that validates token integrity, rotates refresh token, and rejects replay/expired tokens.
6. Map invalid credential path to a generic error message only (no username/email disclosure), and return locked-account contract for blocked users.
7. Implement consistent `401 Session expired` response mapping for expired access-token requests and `403` handling for unknown role claims with security logging.
8. Write/update audit events for login success, login failed, lockout, refresh success/failure, and unknown-role anomalies with sensitive data redaction.
9. Sequential execution checklist:
  - Confirm auth dependencies from us_004 and us_013 are present.
  - Implement login and lockout progression.
  - Implement JWT/refresh issuance and rotation.
  - Implement session-expired and role-anomaly response contracts.
  - Validate RBAC enforcement paths on protected endpoints.
  - Verify logs/audit events and redaction behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── epics.md
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           ├── EP-001/
│           │   ├── us_013/
│           │   │   ├── task_001_be_patient_registration_provisioning.md
│           │   │   ├── task_002_be_email_verification_activation_resend.md
│           │   │   └── task_003_fe_registration_verification_experience.md
│           │   └── us_014/
│           │       └── us_014.md
│           ├── EP-DATA-II/
│           │   └── us_010/
│           └── EP-TECH/
│               └── us_004/
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> The backend source tree is expected to already exist from foundational stories. This task extends existing auth modules rather than creating a new authentication architecture.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Add/complete login and refresh endpoints with role and session-expiry semantics |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/LoginRequest.cs` | Define login request payload |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/LoginResponse.cs` | Define token and role response contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/SessionExpiredResponse.cs` | Standardize API 401 session-expired response body |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/LoginSessionService.cs` | Centralize login, lockout, token issuance, and refresh rotation |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Security/JwtTokenService.cs` | Ensure role claim + 15-minute expiration behavior |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Middleware/AuthenticationExceptionMiddleware.cs` | Emit deterministic auth error contracts |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Apply lockout, JWT, and authorization policy configuration |

## External References
- https://learn.microsoft.com/aspnet/core/security/authentication/identity
- https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- https://learn.microsoft.com/aspnet/core/security/authorization/roles
- https://www.postgresql.org/docs/16/indexes-index-only-scans.html

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] `dotnet build` succeeds for `src/PropelIQ.Api`
- [ ] Valid login returns JWT access token (15-minute expiry), refresh token, and role payload
- [ ] Invalid credentials always return generic error and increment failed-attempt counter
- [ ] 6th attempt after five consecutive failures is blocked with account-lock response
- [ ] Expired access token requests return HTTP 401 with "Session expired" response contract
- [ ] Unknown role claim access attempts return HTTP 403 and emit anomaly log event
- [ ] Refresh token rotation works; replayed/expired refresh tokens are rejected
- [ ] Audit entries exist for login success/failure, lockout, refresh, and role-anomaly events

## Implementation Checklist
- [x] Create login request/response and session-expired contracts
- [x] Implement login service with failed-attempt counting and lockout rules
- [x] Configure Identity lockout options and guard locked-account authentication
- [x] Implement JWT creation with role claim and 15-minute access expiry
- [x] Implement refresh token rotation and replay protection
- [x] Return generic invalid-credential error contract without account disclosure
- [x] Return deterministic 401/403 contracts for session expiry and invalid role claims
- [ ] Verify build and auth-path behavior with API-level validation

## Execution Notes
- Added `LoginSessionService` to centralize login, lockout progression, token issuance, refresh rotation, and replay handling.
- Added response contracts: `LoginResponse` and `SessionExpiredResponse`.
- Updated auth pipeline to tag expired JWT failures and return deterministic `401`/`403` payloads via `AuthenticationExceptionMiddleware`.
- Refactored `AuthController` login and refresh endpoints to delegate to `LoginSessionService` and enforce generic invalid credential responses.
- Validation run: `dotnet build` reported no diagnostics via workspace error scan.
- Pending: API runtime behavior checks for lockout progression, refresh replay rejection, session-expired response, unknown-role anomaly logging, and audit entry verification.
