---
title: "Task 001 – Preferred Slot Swap Orchestration with Concurrency Control and Notifications"
task_id: "task_001"
story_id: "us_023"
epic: "EP-003"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_023 — Preferred Slot Swap Automation
- **Story Location:** .propel/context/tasks/EP-003/us_023/us_023.md
- **Acceptance Criteria:**
  - AC-1: Slot-availability trigger runs swap candidate query for matching `PreferredSlotId` within 30 seconds.
  - AC-2: Earliest `CreatedAt` eligible appointment is chosen and swapped atomically in one transaction.
  - AC-3: Successful swap dispatches SMS and email notification with new slot details within 5 minutes.
  - AC-4: Concurrent swap attempts are guarded by `RowVersion`, with one retry and staff escalation on repeated conflict.
  - AC-5: Swap completion produces downstream notification state consumable by patient dashboard updates.
- **Requirement Tags:** FR-012, FR-013, UC-003, NFR-003, NFR-014, NFR-015
- **Edge Cases:**
  - Direct booking wins race before swap commit; swap aborts cleanly and staff conflict alert is recorded.
  - Released original slot may be claimed independently before waitlist handler runs, without breaking swap integrity.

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

> Backend automation, locking, and notification orchestration task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM / Concurrency | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| Notification | MailKit + SMS provider integration | 4.x + current |
| Cache | Upstash Redis | Redis 7.x |
| Observability | Serilog + AuditLog | 3.x |

> Reuse appointment booking entities and waitlist/notification infrastructure from earlier EP-002 stories.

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
Implement preferred-slot swap automation that promotes eligible appointments to newly available preferred slots with strict transactional integrity, conflict handling, and dual-channel notifications. The pipeline must meet timing constraints, preserve slot consistency, and escalate unresolved conflicts for staff follow-up.

This task owns background job workflow, candidate selection rules, lock conflict handling, and notification dispatch. UI visibility of swap results is handled in task_002.

## Dependent Tasks
- **EP-TECH/us_005** — Mandatory — Hangfire background engine and scheduling infrastructure.
- **EP-DATA-I/us_007** — Mandatory — Appointment/AppointmentSlot schema with `RowVersion`.
- **EP-002/us_019/task_001** — Mandatory — preferred slot field persistence on appointment.
- **EP-002/us_021/task_001** — Recommended — waitlist processing flow after slot release.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Swap/Jobs/PreferredSlotSwapJob.cs | Detect and execute preferred slot swaps |
| CREATE | src/PropelIQ.Api/Modules/Swap/Services/PreferredSlotSwapService.cs | Candidate selection, transaction orchestration, and retry logic |
| CREATE | src/PropelIQ.Api/Modules/Swap/Models/SwapExecutionResult.cs | Swap outcome contract for notifications and staff escalation |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotLifecycleService.cs | Publish slot-available events that trigger swap checks |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Send swap success SMS/email and handle retries |
| MODIFY | src/PropelIQ.Api/Modules/Staff/Services/StaffAlertService.cs | Record unresolved swap conflicts for staff review |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Add swap tracking entity mappings if required |
| MODIFY | src/PropelIQ.Api/Program.cs | Register swap services/jobs and schedule configuration |

## Implementation Plan
1. Add swap job trigger and service contracts for preferred-slot availability events.
2. Query matching appointments by `PreferredSlotId` and select earliest `CreatedAt` deterministically.
3. Execute atomic swap transaction: assign preferred slot, release original slot, and mark preferred slot booked.
4. Enforce optimistic locking with `RowVersion`; retry once on conflict and escalate on repeated failure.
5. Dispatch SMS/email notification payload after successful commit with new slot details.
6. Emit structured audit/telemetry logs for swap attempts, conflicts, retries, and outcomes.
7. Ensure released original slot enters normal availability/waitlist processing path.
8. Sequential execution checklist:
   - Implement swap contracts and candidate selection.
   - Implement transactional swap and lock handling.
   - Integrate notification dispatch and retry policy.
   - Integrate staff escalation for unresolved conflicts.
   - Validate SLA timing and consistency guarantees.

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
│               └── us_023/
│                   └── us_023.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes notification and staff alert modules are available to extend.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Swap/Jobs/PreferredSlotSwapJob.cs | Add background job for preferred slot automation |
| CREATE | src/PropelIQ.Api/Modules/Swap/Services/PreferredSlotSwapService.cs | Add swap orchestration and conflict handling logic |
| CREATE | src/PropelIQ.Api/Modules/Swap/Models/SwapExecutionResult.cs | Define swap processing outcomes |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotLifecycleService.cs | Trigger swap checks on slot availability changes |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Add swap notification payload and retries |
| MODIFY | src/PropelIQ.Api/Modules/Staff/Services/StaffAlertService.cs | Record unresolved swap conflicts for staff |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Register swap tracking persistence model if needed |
| MODIFY | src/PropelIQ.Api/Program.cs | Register swap services and Hangfire schedule |

## External References
- https://docs.hangfire.io/en/latest/background-methods/performing-recurrent-tasks.html
- https://learn.microsoft.com/ef/core/saving/concurrency
- https://learn.microsoft.com/ef/core/saving/transactions

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Swap candidate scan runs within expected trigger window after slot availability
- [ ] Earliest-created eligible appointment is selected deterministically
- [ ] Swap transaction atomically updates preferred and original slot assignments
- [ ] Concurrency conflict path retries once and escalates unresolved case to staff
- [ ] SMS and email notifications are dispatched within 5 minutes after successful swap
- [ ] Audit/log traces capture swap attempt, outcome, and conflict details

## Implementation Checklist
- [ ] Add preferred swap job and service contracts
- [ ] Implement candidate query and earliest-booked selection logic
- [ ] Implement atomic swap transaction with slot state transitions
- [ ] Implement `RowVersion` conflict handling and single retry
- [ ] Implement swap success SMS/email dispatch integration
- [ ] Implement unresolved conflict staff alert path
- [ ] Validate release of original slot into normal availability pipeline
- [ ] Build and verify swap automation behavior
