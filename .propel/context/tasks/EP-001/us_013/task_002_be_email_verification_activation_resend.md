---
title: "Task 002 – Email Verification Activation + Resend Flow"
task_id: "task_002"
story_id: "us_013"
epic: "EP-001"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_013 — Patient Self-Registration with Email Verification
- **Story Location:** .propel/context/tasks/EP-001/us_013/us_013.md
- **Acceptance Criteria:**
  - AC-2: Valid verification link within 24 hours activates the account, confirms the Patient role, and supports redirect to the login success state.
  - AC-4: Expired verification link returns a "Link expired" response and enables resend-verification recovery.
- **Edge Cases:**
  - Double-submit recovery must not create a second account; verification should still activate the original pending account only once.
  - Email-bounce handling remains non-blocking: delivery issues are logged, and resend remains available while the account is still inactive.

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

> Backend activation and recovery task — no direct UI artifact is implemented here.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core Web API | .NET 8 LTS |
| Language | C# | 12 |
| Identity | ASP.NET Core Identity | 8.x |
| ORM | EF Core + Npgsql | 8.x |
| Database | PostgreSQL | 16.x |
| Notifications | Email adapter from us_006 | Existing foundational artifact |
| Audit | Audit log foundation from EP-DATA-II/us_010 | Existing foundational artifact |
| Mobile | N/A | — |

> This task should extend the same user-management module introduced in us_004 and task_001. Do not introduce a separate activation controller or token persistence mechanism unless the Identity provider cannot satisfy the 24-hour expiry requirement.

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
Implement the verification lifecycle after registration: consume the email confirmation token, activate the pending patient account, handle already-used and expired links deterministically, and provide a resend endpoint that issues a new verification message without creating duplicate accounts. The output of this task is the activation API contract the frontend can use to drive SCR-002 and the login success handoff.

This task owns the post-registration backend behavior only. It should not recreate registration request handling and should reuse the registration service outputs from task_001.

## Dependent Tasks
- **us_013/task_001** — Mandatory — registration provisioning endpoint and pending-account creation flow must exist first.
- **us_004/task_001** — Foundational — Identity token providers and auth module baseline must exist.
- **EP-DATA-II/us_010/task_001** — Foundational — audit log persistence should be available for activation events.
- **EP-TECH/us_006/task_001** — Foundational — resend flow depends on the email adapter.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Backend — add verify and resend endpoints |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/VerifyEmailResponse.cs` | Backend — activation and expired-link response contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/ResendVerificationRequest.cs` | Backend — resend request contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/EmailVerificationService.cs` | Backend — token verification, activation, and resend orchestration |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Services/PatientRegistrationService.cs` | Backend — expose pending-account lookup for resend flow |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — register verification service and route dependencies |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — add redirect URL and verification expiry placeholders |

## Implementation Plan
1. Add `EmailVerificationService` to wrap Identity email-confirmation token verification and hide token/redirect logic from controllers.
2. Implement `GET /api/v1/auth/verify-email` or equivalent endpoint that validates user identifier plus token, confirms the email, activates the account, and returns the login redirect payload.
3. Ensure expired or invalid tokens return a deterministic response contract that drives the SCR-002 expired state rather than a generic 500/404.
4. Add `POST /api/v1/auth/resend-verification` that accepts an email address, confirms the account is still pending, and reissues a fresh verification message without leaking whether an active account exists.
5. Mark verification as one-time by returning a safe success state for already-confirmed accounts rather than reactivating or failing noisily.
6. Emit audit events for successful activation and resend requests, and keep token values out of logs.
7. Reuse the same 24-hour verification policy configured in task_001 so expiry behavior remains consistent across generation and validation.
8. Surface controller responses that let the frontend render "Account activated", "Link expired", and resend-success states without additional translation logic.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           ├── EP-001/
│           │   └── us_013/
│           │       ├── us_013.md
│           │       └── task_001_be_patient_registration_provisioning.md
│           ├── EP-DATA-II/
│           │   └── us_010/
│           └── EP-TECH/
│               ├── us_004/
│               └── us_006/
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> The activation slice assumes the registration endpoint and pending-account records already exist. It extends that flow rather than replacing it.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Add email verification and resend endpoints |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/VerifyEmailResponse.cs` | Define success, already-verified, and expired-link payloads |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/ResendVerificationRequest.cs` | Accept resend requests from SCR-002/login recovery |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/EmailVerificationService.cs` | Centralize token validation, activation, resend dispatch, and audit emission |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Services/PatientRegistrationService.cs` | Reuse pending-account lookup and link generation helpers |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Register verification service |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Add login redirect URL and verification-expiry settings |

## External References
- https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm
- https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.confirmemailasync
- https://learn.microsoft.com/aspnet/core/fundamentals/logging

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for `src/PropelIQ.Api`
- [ ] Valid verification link activates the user and returns the login handoff payload
- [ ] Expired or invalid verification link returns the explicit expired/error contract expected by AC-4
- [ ] Resend endpoint only reissues verification for pending inactive accounts
- [ ] Successful activation and resend paths emit audit records without logging token contents
- [ ] Repeating activation against an already confirmed account stays deterministic and non-destructive

## Implementation Checklist
- [ ] Create `EmailVerificationService` to own token validation and resend logic
- [ ] Add verify-email response contract with success and expired states
- [ ] Add resend-verification request contract
- [ ] Expose verification endpoint from `AuthController`
- [ ] Expose resend-verification endpoint from `AuthController`
- [ ] Emit activation and resend audit events with sensitive-data-safe logging
- [ ] Reuse 24-hour verification configuration from task_001
- [ ] Run `dotnet build` and confirm the activation slice compiles cleanly
- [x] Create `EmailVerificationService` to own token validation and resend logic
- [x] Add verify-email response contract with success and expired states
- [x] Add resend-verification request contract
- [x] Expose verification endpoint from `AuthController`
- [x] Expose resend-verification endpoint from `AuthController`
- [x] Emit activation and resend audit events with sensitive-data-safe logging
- [x] Reuse 24-hour verification configuration from task_001
- [x] Run `dotnet build` and confirm the activation slice compiles cleanly — **Build succeeded. 0 Warning(s) 0 Error(s)**