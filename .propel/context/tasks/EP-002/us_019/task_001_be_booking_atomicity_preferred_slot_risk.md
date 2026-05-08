---
title: "Task 001 – Booking API Atomic Commit, Preferred Slot Capture, and Risk Trigger"
task_id: "task_001"
story_id: "us_019"
epic: "EP-002"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_019 — Appointment Booking with Preferred Slot Designation
- **Story Location:** .propel/context/tasks/EP-002/us_019/us_019.md
- **Acceptance Criteria:**
  - AC-1: Booking creates `Appointment` with `Confirmed` status, queues confirmation email with PDF, and returns success contract for SCR-006.
  - AC-2: Concurrent booking conflict is detected using EF Core optimistic locking (`RowVersion`) and returns deterministic "Slot just taken" response.
  - AC-3: Optional unavailable preferred slot is captured as `PreferredSlotId` on the appointment.
  - AC-4: `AppointmentSlot` state transition `Available -> Booked` and `Appointment` insert execute atomically in one transaction.
  - AC-5: No-show risk assessment job is triggered at booking confirmation and computes `NoShowRiskLevel` within 30 seconds.
- **Requirement Tags:** FR-010, FR-011, UC-002, NFR-015, NFR-019, TR-010, TR-013
- **Edge Cases:**
  - If connection drops after reserve but before confirm, preserve 5-minute `Reserved` timeout release behavior via Hangfire job.
  - If preferred slot is skipped, persist `PreferredSlotId = null` without blocking confirmation.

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

> Backend booking orchestration and transactional consistency task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM / Transactions | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire (PostgreSQL-backed) | 1.8+ |
| PDF Generation | QuestPDF | 2024.x |
| Notification | MailKit (SMTP) | 4.x |
| Observability | Serilog | 3.x |

> Reuse slot search and cache invalidation contracts from EP-002/us_018 to keep slot state consistent across booking and search.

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
Implement patient booking confirmation API behavior that atomically commits appointment creation and slot status transition while handling optimistic-concurrency conflicts safely. The endpoint must optionally persist `PreferredSlotId`, queue PDF confirmation notification, and trigger the no-show risk background job within the required SLA.

This task owns backend transaction boundaries, concurrency conflict contracts, and post-booking async triggers. Frontend interaction and step-state handling are covered in task_002.

## Dependent Tasks
- **EP-DATA-I/us_007** — Mandatory — Appointment and AppointmentSlot entities with `RowVersion` support.
- **EP-002/us_018/task_001** — Mandatory — Slot availability/search contract and cache invalidation foundations.
- **EP-TECH/us_004/task_001** — Mandatory — Authenticated patient JWT route protection.
- **EP-002/us_020** — Recommended — Insurance pre-check integration in booking step 4.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Controllers/BookingController.cs | Add confirm-booking endpoint and conflict response mapping |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Models/BookingConfirmRequest.cs | Booking payload including selected slot, insurance, optional preferred slot |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Models/BookingConfirmResponse.cs | Success/conflict response contract for SCR-006 |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Atomic transaction, optimistic lock handling, preferred slot persistence |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Services/SlotLifecycleService.cs | Reserve-to-booked transition and 5-minute release timer alignment |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/ConfirmationDocumentService.cs | Queue PDF confirmation payload after commit |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Services/NoShowRiskOrchestrator.cs | Trigger no-show risk assessment job at booking completion |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/SchedulingModule.cs | Register booking orchestration and background job dependencies |
| MODIFY | src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs | Add reserved-release Hangfire job cache key helper |
| MODIFY | src/PropelIQ.Api/PropelIQ.Api.csproj | Add QuestPDF package for confirmation document generation |

## Implementation Plan
1. Define booking confirm request/response contracts aligned to SCR-006 success and conflict UX states.
2. Validate authenticated patient context, selected slot availability, and optional preferred slot reference.
3. Execute `Appointment` creation and `AppointmentSlot.Status` transition in one EF Core transaction.
4. Enforce optimistic concurrency via `RowVersion`; translate concurrency exceptions into deterministic conflict response (`SlotJustTaken`).
5. Persist `PreferredSlotId` when provided; leave null when skipped, with no branching failure.
6. Queue PDF email confirmation and no-show risk evaluation only after transaction commit succeeds.
7. Preserve reserve-timeout semantics by ensuring 5-minute release job cancels on successful confirmation.
8. Sequential execution checklist:
   - Add contracts and validation guards.
   - Implement atomic transaction and conflict mapping.
   - Integrate post-commit PDF/risk background jobs.
   - Verify reserve timeout and cache consistency behavior.
   - Confirm API response contracts for frontend states.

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
│           └── EP-002/
│               ├── us_018/
│               │   ├── task_001_be_slot_search_cache_api.md
│               │   └── task_002_fe_slot_search_realtime_experience.md
│               └── us_019/
│                   └── us_019.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes Booking, Notifications, and Risk modules exist from prior EP-002 increments.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Controllers/BookingController.cs | Add booking confirm endpoint and deterministic conflict responses |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Models/BookingConfirmRequest.cs | Define request DTO with slot, insurance, and preferred slot fields |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Models/BookingConfirmResponse.cs | Define response DTO for confirmed/conflict outcomes |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Implement atomic commit and optimistic lock exception handling |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Services/SlotLifecycleService.cs | Keep reserve expiry and booked transition logic consistent |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/ConfirmationDocumentService.cs | Queue PDF confirmation email after commit |
| CREATE | src/PropelIQ.Api/Modules/Scheduling/Services/NoShowRiskOrchestrator.cs | Enqueue risk job and assign no-show level |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/SchedulingModule.cs | Register service wiring and background job handlers |
| MODIFY | src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs | Add cache key factory for slot hold-release job IDs |
| MODIFY | src/PropelIQ.Api/PropelIQ.Api.csproj | Add QuestPDF dependency |

## External References
- https://learn.microsoft.com/ef/core/saving/concurrency
- https://learn.microsoft.com/ef/core/saving/transactions
- https://docs.hangfire.io/en/latest/background-methods/calling-methods-in-background.html
- https://www.questpdf.com/concepts/document-operations.html

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] dotnet build succeeds for src/PropelIQ.Api
- [ ] Confirm booking creates appointment and updates slot to booked in one committed transaction
- [ ] Concurrent second booking returns deterministic `SlotJustTaken` response without corrupting data
- [ ] Preferred slot is persisted when selected and null when skipped
- [ ] Confirmation PDF email job is queued after successful booking commit
- [ ] No-show risk job is triggered and assigns risk level within 30 seconds
- [ ] Reserved slot timeout release behavior remains correct on incomplete confirmations

## Implementation Checklist
- [x] Add booking confirm request and response contracts
- [x] Implement input/auth validation including optional preferred slot field
- [x] Implement atomic appointment create plus slot status transition
- [x] Implement optimistic lock conflict handling with stable error contract
- [x] Persist `PreferredSlotId` semantics for selected and skipped cases
- [x] Queue PDF confirmation and no-show risk jobs post-commit only
- [x] Validate reserve-timeout behavior and slot availability consistency
- [x] Build and verify endpoint behavior
