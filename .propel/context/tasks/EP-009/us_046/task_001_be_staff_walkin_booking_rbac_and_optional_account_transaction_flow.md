---
title: "Task 001 – Staff Walk-In Booking RBAC and Optional Account Transaction Flow"
task_id: "task_001"
story_id: "us_046"
epic: "EP-009"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_046 — Staff Walk-In Booking with Optional Patient Account
- **Story Location:** .propel/context/tasks/EP-009/us_046/us_046.md
- **Acceptance Criteria:**
  - AC-1: Enforce Staff-only access for walk-in booking endpoints and return HTTP 403 for Patient role.
  - AC-2: Create walk-in appointment and queue entry using minimum demographics without requiring account creation.
  - AC-3: Support optional patient-account creation and appointment linkage when toggle is enabled.
  - AC-4: Support existing-patient matching and explicit link-or-create choice.
  - AC-5: Write immutable appointment CREATE audit log entry with actor, entity, timestamp, and source IP.
- **Requirement Tags:** FR-008, FR-029, FR-030, UC-008
- **Edge Cases:**
  - If same-day slots are unavailable, create walk-in queue entry without `SlotId` and preserve queue position.
  - If patient-account creation fails, keep booking committed and surface account-creation failure response details.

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

> Backend API and transaction-orchestration task only.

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

> Walk-in booking write path must remain atomic for appointment + queue creation and resilient to optional account-creation failures.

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
Implement Staff walk-in booking backend flow that enforces RBAC restrictions, creates appointments with minimum demographics, supports optional patient-account creation, and persists queue entries for same-day handling. The service must preserve booking success when optional account creation fails and must emit immutable audit entries.

This task owns endpoint contracts, Staff-role authorization, transactional appointment + queue persistence, existing-patient matching, and audit trace requirements.

## Dependent Tasks
- **EP-TECH/us_004/task_001** — Mandatory — requires JWT RBAC enforcement baseline for role-restricted endpoints.
- **EP-DATA-I/us_007/task_001** — Mandatory — requires Appointment and User entity persistence models.
- **EP-009/us_046/task_002** — Consumer dependency — frontend relies on this task's contracts.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/WalkIn/Contracts/CreateWalkInBookingRequest.cs | Request contract for minimum demographics, optional account toggle, and link-or-create mode |
| CREATE | src/PropelIQ.Api/Modules/WalkIn/Services/WalkInBookingService.cs | Orchestrates booking, queue insertion, optional account flow, and failure isolation |
| CREATE | src/PropelIQ.Api/Modules/WalkIn/Queries/SearchWalkInPatientMatchesQuery.cs | Existing-patient match projection for explicit linking |
| MODIFY | src/PropelIQ.Api/Modules/WalkIn/Controllers/WalkInBookingController.cs | Add Staff-only endpoints for create walk-in and patient match search |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Services/SameDayQueueService.cs | Support no-slot queue insertion and queue position assignment |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add immutable CREATE Appointment audit entry with source IP |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Add any required mapping/index updates for walk-in lookup and queue insertion |

## Implementation Plan
1. Add Staff-only walk-in create endpoint and enforce role-based 403 behavior for non-Staff callers.
2. Implement request validation for minimum demographics and explicit link/create choice fields.
3. Persist appointment + queue entry atomically with walk-in confirmed status.
4. Handle no-slot path by creating queue entry without `SlotId` while preserving same-day queue ordering.
5. Implement existing-patient match search endpoint for name/phone-based suggestions.
6. Add optional account-creation branch that links patient account when successful.
7. Isolate optional account-creation failure so booking remains committed and response includes failure detail.
8. Emit immutable CREATE audit entry including actor, entity, entityId, timestamp, and source IP.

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
│           ├── EP-008/
│           │   ├── us_044/
│           │   └── us_045/
│           └── EP-009/
│               └── us_046/
│                   └── us_046.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> us_046 introduces walk-in booking and queue behavior under Staff-only access constraints.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/WalkIn/Contracts/CreateWalkInBookingRequest.cs | Define walk-in create payload including optional account fields |
| CREATE | src/PropelIQ.Api/Modules/WalkIn/Services/WalkInBookingService.cs | Implement booking + queue + optional account orchestration |
| CREATE | src/PropelIQ.Api/Modules/WalkIn/Queries/SearchWalkInPatientMatchesQuery.cs | Implement existing-patient suggestion query |
| MODIFY | src/PropelIQ.Api/Modules/WalkIn/Controllers/WalkInBookingController.cs | Add Staff-only walk-in create/search endpoints |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Services/SameDayQueueService.cs | Support no-slot queue creation path |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add walk-in appointment create audit event |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register mapping/index updates for walk-in flows |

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
- [ ] Patient role receives HTTP 403 on Staff-only walk-in create endpoint.
- [ ] Minimum-demographics walk-in booking creates appointment + queue entry successfully.
- [ ] Optional account-create path links patient account when successful.
- [ ] Account-create failure does not roll back booking and returns account failure details.
- [ ] Existing-patient search returns candidate matches for explicit link-or-create choice.
- [ ] No-slot path creates queue entry with no `SlotId`.
- [ ] Appointment CREATE audit entry is written with source IP.

## Implementation Checklist
- [x] Add walk-in create request contract and validator
- [x] Add Staff-only walk-in create/search endpoints
- [x] Implement appointment plus queue atomic persistence flow
- [x] Implement no-slot queue insertion behavior
- [x] Implement existing-patient match query projection
- [x] Implement optional account-create link branch
- [x] Isolate account-create failures from booking commit
- [x] Add immutable appointment CREATE audit event
