---
title: "Task 002 – Intake Confirmation Persistence and Risk Recalculation"
task_id: "task_002"
story_id: "us_030"
epic: "EP-005"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_030 — AI Conversational Intake with Patient Confirmation
- **Story Location:** .propel/context/tasks/EP-005/us_030/us_030.md
- **Acceptance Criteria:**
  - AC-2: Confirmed or corrected extracted items are accepted item by item before persistence.
  - AC-3: Corrected values replace AI suggestions and original rejected suggestions are not persisted.
  - AC-4: Confirmed submission creates `IntakeRecord` with `Source = AI` and `IsConfirmedByPatient = true`, links it to Appointment, and recalculates no-show risk.
  - AC-5: Timeout or AI failure paths preserve switch-to-manual continuity without corrupting persistence state.
- **Requirement Tags:** FR-017, UC-004, AIR-001, NFR-005
- **Edge Cases:**
  - Schema-invalid AI results never reach persistence endpoints.
  - Manual-form switch preserves confirmed data and avoids partial duplicate IntakeRecord creation.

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

> Backend orchestration and persistence task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| AI Consumer | FastAPI conversational intake sidecar | Python 3.11+ |
| Background Jobs | Hangfire | 1.8+ |
| Observability | Serilog + AuditLog | 3.x |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |

> Persistence must only accept patient-confirmed values and never raw unconfirmed AI suggestions.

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
Implement backend APIs and persistence rules for confirmation-first conversational intake. The API layer must stage AI extraction candidates, accept patient corrections, persist only confirmed values into IntakeRecord, associate the record to the appointment, and trigger risk recalculation after successful submission.

This task owns patient-confirmed write contracts, appointment linkage, and post-submit risk recalculation orchestration.

## Dependent Tasks
- **EP-005/us_030/task_001** — Mandatory — AI extraction outputs and fallback states.
- **EP-DATA-I/us_008** — Mandatory — IntakeRecord entity.
- **EP-003/us_024/task_001** — Recommended — no-show risk recalculation pipeline.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated patient access baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/ConversationalIntakeController.cs | APIs for AI candidate staging, confirmation, correction, and final submit |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/ConversationalIntakeService.cs | Map confirmed items into IntakeRecord-ready data and manage corrections |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ConfirmedIntakeItemDto.cs | Contracts for confirmed and corrected intake items |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ConversationalIntakeSessionDto.cs | Session state contract for AI/manual handoff |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/IntakeRecordService.cs | Persist `Source = AI` and `IsConfirmedByPatient = true` only after final submit |
| MODIFY | src/PropelIQ.Api/Modules/Risk/Jobs/NoShowRiskScoringJob.cs | Accept intake-confirmation-triggered recalculation requests |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Add session/candidate persistence if needed and appointment linkage updates |
| MODIFY | src/PropelIQ.Api/Program.cs | Register conversational intake APIs and service dependencies |

## Implementation Plan
1. Define session-level contracts for AI candidate items, patient confirmations, and manual-mode carryover.
2. Add endpoint(s) to receive candidate extraction payloads from the sidecar and expose them to the patient session.
3. Add correction and acceptance flows that overwrite prior AI suggestions with patient-confirmed values.
4. Prevent rejected or unconfirmed AI suggestions from reaching IntakeRecord persistence.
5. On final submit, persist IntakeRecord with `Source = AI`, `IsConfirmedByPatient = true`, and appointment linkage.
6. Trigger no-show risk recalculation after successful intake submission.
7. Preserve idempotent behavior to avoid duplicate intake records on retries or manual-mode switches.
8. Sequential execution checklist:
   - Add DTOs and conversational intake service.
   - Add confirmation and correction endpoints.
   - Add final submit persistence path.
   - Add risk recalculation trigger.
   - Validate idempotency and non-persistence of rejected suggestions.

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
│           └── EP-005/
│               └── us_030/
│                   └── us_030.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes patient identity and confirmed appointment context are already available in the intake workflow.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/ConversationalIntakeController.cs | Add confirmation-first conversational intake endpoints |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/ConversationalIntakeService.cs | Implement confirmation and correction orchestration |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ConfirmedIntakeItemDto.cs | Define confirmed/corrected intake item contracts |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ConversationalIntakeSessionDto.cs | Define staged session state contract |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/IntakeRecordService.cs | Persist only patient-confirmed AI intake data |
| MODIFY | src/PropelIQ.Api/Modules/Risk/Jobs/NoShowRiskScoringJob.cs | Trigger recalculation after AI intake confirmation |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Add persistence support for session or appointment linkage updates |
| MODIFY | src/PropelIQ.Api/Program.cs | Register conversational intake services |

## External References
- https://learn.microsoft.com/aspnet/core/web-api
- https://learn.microsoft.com/ef/core/saving/basic
- https://learn.microsoft.com/aspnet/core/security/authorization/roles

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Confirmed and corrected intake items can be staged and submitted per appointment
- [ ] Rejected AI suggestions are never persisted
- [ ] Final submit creates IntakeRecord with `Source = AI` and `IsConfirmedByPatient = true`
- [ ] IntakeRecord is linked to the correct appointment
- [ ] No-show risk recalculation is triggered after successful submit
- [ ] Retry or manual-switch paths do not create duplicate records

## Implementation Checklist
- [ ] Add conversational intake session and confirmed-item DTOs
- [ ] Implement confirmation and correction endpoints
- [ ] Prevent unconfirmed AI suggestions from persisting
- [ ] Persist IntakeRecord only on final confirmed submit
- [ ] Link AI intake record to appointment
- [ ] Trigger no-show risk recalculation after submit
- [ ] Preserve idempotent behavior across retries and manual switch
- [ ] Build and verify end-to-end confirmation-first persistence behavior
