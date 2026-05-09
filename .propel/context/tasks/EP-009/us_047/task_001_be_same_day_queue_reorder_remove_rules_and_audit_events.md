---
title: "Task 001 – Same-Day Queue Reorder/Remove Rules and Audit Events"
task_id: "task_001"
story_id: "us_047"
epic: "EP-009"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_047 — Same-Day Queue Management with Keyboard Reordering
- **Story Location:** .propel/context/tasks/EP-009/us_047/us_047.md
- **Acceptance Criteria:**
  - AC-1: Return same-day queue in stable ordered form with patient name, appointment type, and queue position.
  - AC-2: Persist queue reorder actions from up/down position updates without requiring mouse-specific semantics.
  - AC-4: Require explicit confirmation token/state before remove action is finalized.
  - AC-5: Write audit entries for add, reorder, and remove with Staff ID, patient ID, queue position change, and timestamp.
- **Requirement Tags:** FR-031, UC-008
- **Edge Cases:**
  - Moving first item up is a no-op with no persisted change.
  - Queue-remove or reorder behavior must remain consistent when queue item is already at boundary positions.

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

> Backend queue state mutation and projection task only.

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

> Queue position changes must be deterministic, concurrency-safe, and idempotent at position boundaries.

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
Implement same-day queue backend APIs and service logic for ordered retrieval, position reordering, and controlled removal with confirmation semantics. Queue mutations must preserve ordering integrity, support no-op boundaries, and produce immutable audit entries for operational traceability.

This task owns queue list projection, reorder/remove mutation contracts, position-boundary behavior, and audit event persistence for queue actions.

## Dependent Tasks
- **EP-009/us_046/task_001** — Mandatory — requires walk-in queue insertion baseline.
- **EP-TECH/us_004/task_001** — Mandatory — requires Staff-role authorization guards.
- **EP-DATA-I/us_007/task_001** — Mandatory — requires queue and appointment persistence entities.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Queue/Contracts/ReorderQueueItemRequest.cs | Contract for position move action and confirmation metadata |
| CREATE | src/PropelIQ.Api/Modules/Queue/Services/QueueReorderingService.cs | Queue up/down reorder logic with boundary no-op behavior |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Controllers/SameDayQueueController.cs | Add ordered list query and reorder/remove endpoints |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Queries/GetSameDayQueueQuery.cs | Return ordered queue projection with name/type/position |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Services/QueueRemovalService.cs | Enforce explicit confirm path before destructive remove |
| MODIFY | src/PropelIQ.Api/Modules/Audit/Services/AuditLogService.cs | Write QUEUE_ADD, QUEUE_REORDER, and QUEUE_REMOVE audit events |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Add queue ordering indexes/concurrency mapping updates |

## Implementation Plan
1. Add Staff-only ordered same-day queue retrieval endpoint with stable queue-position sort.
2. Implement up/down queue move service with transaction-safe position swaps.
3. Guard boundary moves so first-up and last-down operations are no-op with no DB writes.
4. Add explicit remove-confirmation workflow contract to prevent accidental destructive removal.
5. Persist remove action only after confirmation passes service validation.
6. Ensure queue projection includes required UI display fields (patient name, appointment type, queue position).
7. Write immutable audit events for add, reorder, and remove actions including position deltas.
8. Add concurrency-safe handling to avoid duplicate or inconsistent positions under simultaneous edits.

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
│               │   ├── us_046.md
│               │   ├── task_001_be_staff_walkin_booking_rbac_and_optional_account_transaction_flow.md
│               │   └── task_002_fe_scr014_walkin_booking_form_link_or_create_and_access_feedback.md
│               └── us_047/
│                   └── us_047.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> us_047 extends queue operations from walk-in insertion to full same-day queue management controls.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Queue/Contracts/ReorderQueueItemRequest.cs | Add contract for queue reorder mutation payload |
| CREATE | src/PropelIQ.Api/Modules/Queue/Services/QueueReorderingService.cs | Implement queue reorder and boundary no-op logic |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Controllers/SameDayQueueController.cs | Expose ordered list, reorder, and confirm-remove endpoints |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Queries/GetSameDayQueueQuery.cs | Return UI-ready ordered queue projection |
| MODIFY | src/PropelIQ.Api/Modules/Queue/Services/QueueRemovalService.cs | Add explicit confirmation gate before remove |
| MODIFY | src/PropelIQ.Api/Modules/Audit/Services/AuditLogService.cs | Add queue action audit entries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register index/concurrency updates for queue ordering |

## External References
- https://learn.microsoft.com/ef/core/saving/transactions
- https://learn.microsoft.com/aspnet/core/security/authorization/roles
- https://learn.microsoft.com/ef/core/saving/concurrency

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for backend API.
- [ ] Ordered queue API returns name, appointment type, and queue position fields.
- [ ] Up/down reorder updates queue positions correctly.
- [ ] First-up and last-down attempts are no-op with no persisted changes.
- [ ] Remove action requires explicit confirmation before persistence.
- [ ] Queue add/reorder/remove actions write expected audit entries.
- [ ] Concurrent reorder requests do not produce duplicate queue positions.

## Implementation Checklist
- [x] Add reorder request contract and validation
- [x] Implement ordered queue retrieval projection
- [x] Implement transactional up/down reorder service
- [x] Add boundary no-op guards for first/last positions
- [x] Implement confirm-before-remove service flow
- [x] Expose queue reorder/remove controller endpoints
- [x] Add queue action audit event persistence
- [x] Validate queue consistency under concurrent updates
