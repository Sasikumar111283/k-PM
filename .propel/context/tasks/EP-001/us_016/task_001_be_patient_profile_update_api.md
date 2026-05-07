---
title: "Task 001 – Patient Profile Read and Update API with PHI Re-Encryption"
task_id: "task_001"
story_id: "us_016"
epic: "EP-001"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_016 — Patient Self-Service Profile Edit
- **Story Location:** .propel/context/tasks/EP-001/us_016/us_016.md
- **Acceptance Criteria:**
  - AC-1: Profile endpoint returns current demographic, contact, and insurance values for authenticated patient.
  - AC-2: Profile update persists values and re-encrypts PHI fields using Data Protection API.
  - AC-3: Invalid values return field-level validation errors and do not overwrite valid existing data.
  - AC-4: Profile update writes AuditLog entry with user, action, entity, timestamp, and source IP.
- **Requirement Tags:** FR-007, NFR-006, DR-012, UXR-202, UXR-601, UXR-504
- **Edge Cases:**
  - Email update to an already-used email returns deterministic validation error and no update.
  - Concurrent saves from multiple tabs follow last-write-wins semantics and both writes are auditable.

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

> Backend API and persistence task; no direct UI rendering in this slice.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Authentication | ASP.NET Core Identity + JWT | .NET 8 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Security | .NET Data Protection API | .NET 8 |
| Audit | AuditLog foundation | Existing EP-DATA-II artifact |
| Frontend Consumer | React SPA | 18.x |

> Reuse existing user and auth modules from EP-TECH/us_004 and EP-001/us_013; do not create parallel profile entities.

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
Implement authenticated patient profile retrieval and update endpoints for SCR-011. The update path must validate inputs, prevent duplicate email collisions, re-encrypt PHI values before persistence, and emit required audit entries. API response contracts must support frontend inline validation mapping and success toast triggers.

This task owns backend behavior only. Form UX and toast behavior are implemented in task_002.

## Dependent Tasks
- **EP-TECH/us_004/task_001** — Mandatory — authenticated user context and JWT claims pipeline must exist.
- **EP-001/us_013/task_001** — Mandatory — verified patient account and user schema must exist.
- **EP-DATA-II/us_010/task_001** — Mandatory — AuditLog table and audit write path must exist.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Controllers/ProfileController.cs | Add GET and PUT endpoints scoped to authenticated patient |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileViewResponse.cs | Profile read contract for pre-populated form |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateRequest.cs | Profile update request with validation annotations |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateResponse.cs | Success and field-error response contract |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Services/ProfileService.cs | Orchestrate read/update, encryption, uniqueness checks |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/EncryptionService.cs | Reuse Data Protection routines for profile PHI fields |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Ensure profile update action event contract is captured |
| MODIFY | src/PropelIQ.Api/Program.cs | Register profile service and validation behavior |

## Implementation Plan
1. Add authenticated profile read endpoint that resolves current user from token claims and returns profile fields for SCR-011 pre-population.
2. Add profile update request model with explicit field validation rules (phone format, required fields, insurance constraints).
3. Enforce patient-only self-edit authorization so users can update only their own profile record.
4. Add duplicate email check that returns field-specific validation message without persisting changes.
5. Re-encrypt changed PHI fields (name, email, phone, DOB, insurance values) before saving to PostgreSQL.
6. Persist updates with last-write-wins semantics and return normalized updated payload for frontend state refresh.
7. Emit audit log record with required metadata: userId, action UPDATE, entity User, entityId, timestamp, source IP.
8. Sequential execution checklist:
   - Implement contracts and service.
   - Wire authorization and validation.
   - Add PHI re-encryption and persistence.
   - Add audit logging.
   - Verify response/error contracts.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-001/
│               ├── us_013/
│               │   ├── task_001_be_patient_registration_provisioning.md
│               │   └── task_002_be_email_verification_activation_resend.md
│               └── us_016/
│                   └── us_016.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes API source tree exists from foundational backend stories and extends existing user-management module.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Controllers/ProfileController.cs | Add authenticated patient profile read and update endpoints |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileViewResponse.cs | Return profile values for pre-populated UI form |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateRequest.cs | Accept validated profile update payload |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateResponse.cs | Return success and field-error structures |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Services/ProfileService.cs | Handle update orchestration, email uniqueness, and encryption |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/EncryptionService.cs | Apply Data Protection encryption for changed PHI fields |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Record profile UPDATE actions with required metadata |
| MODIFY | src/PropelIQ.Api/Program.cs | Register profile service and request validation behavior |

## External References
- https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- https://learn.microsoft.com/aspnet/core/mvc/models/validation
- https://learn.microsoft.com/aspnet/core/security/data-protection/introduction

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Authenticated patient can retrieve own profile with pre-populated fields
- [ ] Valid updates persist and return success contract
- [ ] Updated PHI fields are re-encrypted before persistence
- [ ] Invalid field submission returns field-specific validation errors and preserves other values
- [ ] Duplicate email submission returns inline-mappable field error and no data update
- [ ] Audit log entry is written for profile update with required attributes

## Implementation Checklist
- [ ] Add profile read and update contracts
- [ ] Implement patient-scoped authorization for self-service profile edit
- [ ] Implement server-side validation and field error mapping
- [ ] Add duplicate email guard for update path
- [ ] Re-encrypt PHI fields before database save
- [ ] Persist profile changes and return normalized response
- [ ] Emit audit log for each successful update
- [ ] Build and verify API profile-edit behavior
