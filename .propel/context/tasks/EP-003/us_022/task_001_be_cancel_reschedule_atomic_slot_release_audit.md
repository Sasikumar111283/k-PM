---
title: "Task 001 – Cancel/Reschedule API with Atomic Slot Release, Waitlist Trigger, and Audit"
task_id: "task_001"
story_id: "us_022"
epic: "EP-003"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_022 — Patient Self-Service Appointment Cancel and Reschedule
- **Story Location:** .propel/context/tasks/EP-003/us_022/us_022.md
- **Acceptance Criteria:**
  - AC-1: Cancellation requires explicit confirmation flow contract before state mutation.
  - AC-2: Cancel operation transitions `Appointment -> Cancelled`, `AppointmentSlot -> Available`, invalidates slot cache, and triggers waitlist processing within 5 minutes.
  - AC-3: Reschedule flow supports redirect to slot search with appointment-type context and atomically replaces old appointment on successful rebook.
  - AC-4: Cancellation writes audit entry with `UPDATE`, `Appointment`, `EntityId`, `ActorUserId`, and timestamp.
- **Requirement Tags:** FR-016, UC-006, UC-002, TR-004, TR-010, NFR-015
- **Edge Cases:**
  - Cancellation request for `Arrived` appointment is blocked with deterministic staff-contact error.
  - Slot release failure rolls back entire cancellation transaction and returns retry-safe error response.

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

> Backend workflow and consistency guarantees task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM / Transactions | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Cache | Upstash Redis | Redis 7.x |
| Background Jobs | Hangfire | 1.8+ |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog + AuditLog | 3.x |

> Reuse booking foundations from EP-002/us_019 and waitlist processing from EP-002/us_021.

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
Implement authenticated patient cancellation and reschedule backend behavior with strict transaction boundaries, deterministic validation errors, and post-cancel waitlist processing. The cancellation path must guarantee atomic consistency across appointment, slot, cache invalidation, and audit recording; reschedule must atomically finalize new booking while cancelling original appointment.

This task owns API/service behavior and data integrity. SCR-007 interaction flow and modal UX are handled in task_002.

## Dependent Tasks
- **EP-DATA-I/us_007** — Mandatory — Appointment and AppointmentSlot entities.
- **EP-002/us_018/task_001** — Mandatory — slot cache invalidation contract.
- **EP-002/us_021/task_001** — Mandatory — waitlist processing pipeline.
- **EP-TECH/us_004/task_001** — Mandatory — patient authentication and authorization.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Controllers/PatientAppointmentsController.cs | Add cancel/reschedule endpoints and response contracts |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/CancelAppointmentRequest.cs | Define cancel confirmation payload |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/RescheduleAppointmentRequest.cs | Define reschedule context payload |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/AppointmentLifecycleService.cs | Implement cancel transaction, status guards, and slot release |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/RescheduleOrchestrator.cs | Implement atomic old-cancel/new-book flow |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotAvailabilityCacheService.cs | Invalidate affected keys after cancellation/reschedule |
| MODIFY | src/PropelIQ.Api/Modules/Waitlist/Jobs/WaitlistAvailabilityJob.cs | Trigger expedited processing after cancellation |
| MODIFY | src/PropelIQ.Api/Modules/Audit/Services/AuditLogWriter.cs | Persist cancellation audit event fields |

## Implementation Plan
1. Add patient-scoped cancel and reschedule request/response contracts.
2. Validate appointment ownership and disallow cancellation for `Arrived` state.
3. Execute cancellation as single transaction: appointment status update, slot release, cache invalidation marker, and audit write.
4. Roll back transaction on any slot release or persistence failure and return retry-safe error contract.
5. Trigger Hangfire waitlist processing within 5-minute SLA after successful cancellation.
6. Implement reschedule orchestration that opens slot-search context and atomically cancels original upon successful new booking commit.
7. Emit structured logs for cancellation/reschedule outcomes and audit references.
8. Sequential execution checklist:
   - Add contracts and guard validations.
   - Implement cancel transaction and rollback behavior.
   - Integrate cache invalidation and waitlist trigger.
   - Add reschedule atomic orchestration.
   - Validate audit coverage and endpoint contracts.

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
│           ├── EP-002/
│           │   ├── us_019/
│           │   ├── us_021/
│           │   └── ...
│           └── EP-003/
│               └── us_022/
│                   └── us_022.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes booking, waitlist, and audit modules are already in place from prior stories.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Controllers/PatientAppointmentsController.cs | Add cancel/reschedule endpoints with deterministic errors |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/CancelAppointmentRequest.cs | Define cancellation request DTO |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/RescheduleAppointmentRequest.cs | Define reschedule request DTO |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/AppointmentLifecycleService.cs | Implement atomic cancel and slot release logic |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/RescheduleOrchestrator.cs | Implement atomic reschedule behavior |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotAvailabilityCacheService.cs | Invalidate slot cache on appointment changes |
| MODIFY | src/PropelIQ.Api/Modules/Waitlist/Jobs/WaitlistAvailabilityJob.cs | Trigger/accelerate waitlist processing after cancellation |
| MODIFY | src/PropelIQ.Api/Modules/Audit/Services/AuditLogWriter.cs | Add required appointment update audit fields |

## External References
- https://learn.microsoft.com/ef/core/saving/transactions
- https://learn.microsoft.com/ef/core/saving/concurrency
- https://docs.hangfire.io/en/latest/background-methods/performing-recurrent-tasks.html

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Cancel endpoint requires explicit confirmation and only allows patient-owned appointments
- [ ] Cancelling confirmed appointment updates appointment and slot states atomically
- [ ] Cache invalidation and waitlist processing trigger after successful cancellation
- [ ] Cancellation for `Arrived` appointment returns deterministic blocked error
- [ ] Slot-release failure causes full transaction rollback and retry-safe response
- [ ] Reschedule flow atomically cancels old appointment after successful new booking
- [ ] Audit log contains required update event fields for cancellation

## Implementation Checklist
- [ ] Add cancel and reschedule request/response contracts
- [ ] Implement ownership/state validation including `Arrived` guard
- [ ] Implement atomic cancellation with slot release and rollback behavior
- [ ] Integrate slot cache invalidation on cancellation/reschedule
- [ ] Trigger waitlist processing within SLA after cancellation
- [ ] Implement atomic reschedule orchestration across old/new appointments
- [ ] Persist required cancellation audit log fields
- [ ] Build and verify endpoint behavior
