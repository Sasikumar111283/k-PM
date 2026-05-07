---
title: "Task 001 – Staff Arrival Transition RBAC, Idempotency, and Audit"
task_id: "task_001"
story_id: "us_048"
epic: "EP-009"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_048 — Staff-Only Arrival Marking and Check-In Recording
- **Story Location:** .propel/context/tasks/EP-009/us_048/us_048.md
- **Acceptance Criteria:**
  - AC-1: Mark-as-arrived transition updates appointment status to `Arrived`, stores `ArrivedAt`, and supports queue/detail triggers.
  - AC-2: Persist immutable CHECKIN audit event with Staff actor, appointment entity, timestamp, and source IP.
  - AC-3: Reject Patient-role token calls to arrive endpoint with HTTP 403.
  - AC-4: Allow late-arrival marking and persist optional late-arrival note.
- **Requirement Tags:** FR-032, FR-033, UC-009, UXR-402
- **Edge Cases:**
  - Re-marking an already arrived appointment is idempotent: `ArrivedAt` unchanged, warning logged, no duplicate audit entry.
  - Walk-in appointment without linked patient account still permits arrival marking against demographic booking record.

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

> Backend status-transition and audit-control task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL + pgvector extension | PostgreSQL 16 |
| Authentication | ASP.NET Core Identity + JWT | .NET 8 |
| Jobs/Telemetry | Hangfire + Serilog | 1.8+ / 3.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | N/A |

> Arrival transition must be role-restricted, idempotent, and transaction-safe.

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
Implement Staff-only check-in transition handling for appointments so arrival can be marked from queue or appointment views while preventing patient self-check-in. The service must support late arrivals, preserve idempotency on repeated arrival actions, and write immutable CHECKIN audit records.

This task owns arrive endpoint authorization, status mutation semantics, idempotent replay handling, and audit persistence.

## Dependent Tasks
- **EP-009/us_046/task_001** — Mandatory — requires walk-in appointment creation baseline.
- **EP-009/us_047/task_001** — Recommended — aligns queue-based appointment operations with status transitions.
- **EP-TECH/us_004/task_001** — Mandatory — requires JWT role guard enforcement.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Appointments/Contracts/MarkAppointmentArrivedRequest.cs | Add request contract with optional late-arrival note |
| CREATE | src/PropelIQ.Api/Modules/Appointments/Services/AppointmentArrivalService.cs | Implement arrival transition, idempotency, and warning logging |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Controllers/AppointmentController.cs | Add Staff-only `PATCH /api/v1/appointments/{id}/arrive` endpoint |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Services/AppointmentStatusService.cs | Support `Arrived` transition rules and timestamp handling |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add immutable CHECKIN audit event handling |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Add optional note mapping/index updates for arrival metadata |
| MODIFY | src/PropelIQ.Api/Modules/Security/AuthorizationPolicies.cs | Enforce Staff-only policy for arrival transition endpoint |

## Implementation Plan
1. Add Staff-only arrive endpoint contract with optional late-arrival note field.
2. Enforce role policy so Patient tokens always receive HTTP 403 on arrival endpoint.
3. Implement atomic status transition to `Arrived` with one-time `ArrivedAt` population.
4. Preserve idempotent behavior for repeated arrive calls and avoid overwriting `ArrivedAt`.
5. Log idempotent replay as warning without creating duplicate CHECKIN audit event.
6. Persist optional late-arrival note when Staff provides it.
7. Ensure walk-in appointments without linked user account can still transition to `Arrived`.
8. Emit immutable CHECKIN audit entries with actor, appointment id, timestamp, and source IP.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   ├── design.md
│       │   ├── models.md
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       └── tasks/
│           └── EP-009/
│               ├── us_046/
│               │   ├── task_001_be_staff_walkin_booking_rbac_and_optional_account_transaction_flow.md
│               │   └── task_002_fe_scr014_walkin_booking_form_link_or_create_and_access_feedback.md
│               ├── us_047/
│               │   ├── task_001_be_same_day_queue_reorder_remove_rules_and_audit_events.md
│               │   └── task_002_fe_scr015_keyboard_queue_reordering_and_confirm_remove_accessibility.md
│               └── us_048/
│                   └── us_048.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> us_048 extends staff queue and appointment operations to enforce check-in attribution and role restrictions.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Appointments/Contracts/MarkAppointmentArrivedRequest.cs | Add arrival mutation payload with optional note |
| CREATE | src/PropelIQ.Api/Modules/Appointments/Services/AppointmentArrivalService.cs | Implement arrival transition workflow and idempotency |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Controllers/AppointmentController.cs | Expose Staff-only arrive transition endpoint |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Services/AppointmentStatusService.cs | Add `Arrived` transition invariants and timestamp behavior |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add CHECKIN audit entry path |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register arrival-note and status mapping updates |
| MODIFY | src/PropelIQ.Api/Modules/Security/AuthorizationPolicies.cs | Ensure Staff-only authorization for arrival transition |

## External References
- https://learn.microsoft.com/aspnet/core/security/authorization/roles
- https://learn.microsoft.com/ef/core/saving/transactions
- https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for backend API.
- [ ] Staff arrival request sets appointment status to `Arrived` and stores `ArrivedAt`.
- [ ] Patient token request to arrival endpoint returns HTTP 403.
- [ ] Optional late-arrival note persists when provided.
- [ ] Repeated arrival request is idempotent and does not overwrite `ArrivedAt`.
- [ ] Idempotent replay does not create duplicate CHECKIN audit entry.
- [ ] Walk-in appointment without linked account can be marked arrived.
- [ ] CHECKIN audit entry includes actor, role, appointment id, timestamp, and source IP.

## Implementation Checklist
- [ ] Add mark-arrived request contract and validation
- [ ] Add Staff-only arrival endpoint and policy guard
- [ ] Implement `Arrived` status transition service
- [ ] Add optional late-arrival note persistence
- [ ] Add idempotent re-mark behavior and warning logging
- [ ] Add duplicate-audit prevention for re-mark attempts
- [ ] Ensure walk-in demographic-only appointments support arrival
- [ ] Add immutable CHECKIN audit event generation
