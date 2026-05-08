---
title: "Task 001 – Patient Registration Provisioning + Verification Dispatch"
task_id: "task_001"
story_id: "us_013"
epic: "EP-001"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_013 — Patient Self-Registration with Email Verification
- **Story Location:** .propel/context/tasks/EP-001/us_013/us_013.md
- **Acceptance Criteria:**
  - AC-1: Valid registration request creates an inactive patient account, sends an email verification link, and returns the confirmation payload needed for the "Check your email" screen.
  - AC-3: Attempt to register an already active email returns an inline-safe duplicate-email response and exposes the password reset handoff.
  - AC-5: Invalid registration payload is rejected with field-level validation errors; no account is created.
- **Edge Cases:**
  - Double-submit on the registration form detects an existing pending account and returns the same verification-pending response instead of creating a duplicate user.
  - Verification email delivery failure is logged by the notification adapter; the account remains inactive and recoverable through resend flow.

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

> Backend API task — no direct UI implementation in this slice.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core Web API | .NET 8 LTS |
| Language | C# | 12 |
| Identity | ASP.NET Core Identity | 8.x |
| ORM | EF Core + Npgsql | 8.x |
| Database | PostgreSQL | 16.x |
| Notifications | Email adapter from us_006 | Existing foundational artifact |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> Registration should reuse the Identity foundation from us_004, the user schema from us_007, and PHI protection from us_012. Do not introduce a parallel auth or user store.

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
Implement the registration provisioning endpoint that accepts patient identity and demographic input, validates the payload, creates or reuses an inactive account, and dispatches the email verification message required by UC-001. The endpoint must stay idempotent for pending accounts, must not reveal whether a given inactive address exists beyond the approved UX contract, and must preserve the existing Identity-based security model.

This task owns the initial account creation slice only: request validation, duplicate-email handling, pending-account recovery, Patient-role assignment for newly created accounts, and email verification dispatch trigger.

## Dependent Tasks
- **us_004/task_001** — Foundational — ASP.NET Core Identity, JWT infrastructure, and `AuthController` baseline must exist.
- **us_007** — Foundational — `AppUser` demographic fields and persisted user schema must exist.
- **us_012/task_001** — Foundational — PHI value protection for demographic fields must already be wired.
- **EP-TECH/us_006/task_001** — Foundational — email notification adapter must be available for verification dispatch.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Backend — add `POST /api/v1/auth/register` |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/RegisterPatientRequest.cs` | Backend — registration request contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/RegisterPatientResponse.cs` | Backend — verification-pending response contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/PatientRegistrationService.cs` | Backend — orchestration for create-or-reuse pending accounts |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/PasswordPolicyValidator.cs` | Backend — shared complexity validation aligned to Identity options |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Entities/AppUser.cs` | Backend — confirm required patient demographic fields and pending-state metadata |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — register new services and bind verification token lifespan config |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — add registration + email verification settings placeholders |

## Implementation Plan
1. Add `RegisterPatientRequest` with explicit fields for email, password, full name, date of birth, and phone number, and enforce fail-fast model validation.
2. Implement `PasswordPolicyValidator` so request validation and Identity password options stay in sync rather than duplicating regex logic in controllers.
3. Add `PatientRegistrationService` to encapsulate create-or-reuse behavior: active duplicate returns conflict contract, pending duplicate returns existing verification-pending contract, new email creates inactive account.
4. Persist the user with `EmailConfirmed = false` and assign the `Patient` role only after the registration record is accepted for later activation flow.
5. Generate an email confirmation token via Identity token providers and construct the verification URL payload expected by the notification adapter.
6. Dispatch the verification email through the existing email adapter and surface a stable response payload for SCR-002 without leaking internal token values.
7. Add structured logging around duplicate-email, create, and delivery-failure paths with no plaintext password or PHI in logs.
8. Expose `POST /api/v1/auth/register` in `AuthController` and return field-safe validation and duplicate-email responses that the SPA can map directly to inline errors.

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
│           ├── EP-001/
│           │   └── us_013/
│           │       └── us_013.md
│           ├── EP-DATA-I/
│           │   └── us_007/
│           ├── EP-DATA-II/
│           │   └── us_012/
│           └── EP-TECH/
│               ├── us_004/
│               └── us_006/
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> The implementation repo is still being built story-by-story. This task assumes the dependent backend foundation stories have already created the `src/PropelIQ.Api` solution structure.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Add registration endpoint and response mapping |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/RegisterPatientRequest.cs` | Define validated registration payload |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/RegisterPatientResponse.cs` | Return check-email and duplicate-email contracts |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/PatientRegistrationService.cs` | Centralize create, duplicate detection, pending-account idempotency, and dispatch trigger |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/PasswordPolicyValidator.cs` | Keep password validation consistent with Identity configuration |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Entities/AppUser.cs` | Confirm demographic properties required by registration are present |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Register registration service and configure token lifespan settings |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Add `Registration` or `Verification` configuration placeholders |

## External References
- https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm
- https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration
- https://learn.microsoft.com/ef/core/modeling/entity-properties

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for `src/PropelIQ.Api`
- [ ] Registration endpoint returns 201/200 verification-pending contract for new and pending accounts
- [ ] Duplicate active email path returns the contract expected by AC-3 without creating a new user
- [ ] Model validation returns field-specific errors for invalid payloads and weak passwords
- [ ] Email verification link generation uses Identity token providers and 24-hour expiry configuration
- [ ] Structured logs contain correlation details but no plaintext password, token, or PHI values

## Implementation Checklist
- [x] Create `RegisterPatientRequest` and `RegisterPatientResponse` contracts
- [x] Implement shared password-complexity validation aligned to Identity options
- [x] Add `PatientRegistrationService` with create-or-reuse pending-account behavior
- [x] Persist new users with `EmailConfirmed = false` and inactive registration state
- [x] Generate email verification URL and dispatch through existing email adapter
- [x] Add duplicate-email handling for active accounts and idempotent handling for pending accounts
- [x] Expose `POST /api/v1/auth/register` from `AuthController`
- [x] Run `dotnet build` and confirm the registration slice compiles cleanly — **Build succeeded. 0 Warning(s) 0 Error(s)**