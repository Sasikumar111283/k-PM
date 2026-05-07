---
title: "Task 001 – Manual Intake Persistence and Existing Record Edit Mode"
task_id: "task_001"
story_id: "us_031"
epic: "EP-005"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_031 — Manual Intake Form as Always-Available Alternative
- **Story Location:** .propel/context/tasks/EP-005/us_031/us_031.md
- **Acceptance Criteria:**
  - AC-1: Backend exposes the full manual intake data model matching AI-captured intake fields.
  - AC-2: Manual submit creates `IntakeRecord` with `Source = Manual` and `IsConfirmedByPatient = true`, linked to Appointment, with no AI processing triggered.
  - AC-3: Validation rejects missing required fields and preserves submitted valid values through response contracts.
  - AC-4: Manual intake remains operable when AI pipeline is unavailable and can be activated as the primary intake path.
- **Requirement Tags:** FR-018, UC-004, AIR-007, NFR-013, DR-004
- **Edge Cases:**
  - If an appointment already has a submitted intake record, API returns edit-mode state and updates `LastEditedAt` instead of creating a duplicate record.
  - If AI availability changes mid-session, manual intake persistence remains bound to manual mode unless patient explicitly switches.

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

> Backend manual form persistence and fallback activation task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog + AuditLog | 3.x |
| AI Dependency | AI availability feature flag / status integration | Project standard |
| Mobile | N/A | N/A |

> Design guidance requires manual intake to remain fully available independently of AI pipeline status.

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
Implement the manual intake API path so patients can always submit structured intake data, regardless of AI service health. The backend must create or update a single IntakeRecord per appointment, validate required fields, preserve manual source attribution, and expose availability metadata so the frontend can automatically activate manual mode when AI is unavailable.

This task owns manual intake write contracts, edit-mode retrieval, validation handling, and AI-independent operation guarantees.

## Dependent Tasks
- **EP-DATA-I/us_008** — Mandatory — IntakeRecord entity and storage fields.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated patient API baseline.
- **EP-005/us_030/task_002** — Recommended — shared intake persistence patterns and appointment linkage.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/ManualIntakeController.cs | Manual intake load, submit, and edit-mode endpoints |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/ManualIntakeService.cs | Validation, create-or-update behavior, and AI fallback activation metadata |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ManualIntakeDto.cs | Structured manual form request and response contracts |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ManualIntakeAvailabilityDto.cs | AI availability and active-mode contract for frontend |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/IntakeRecordService.cs | Persist `Source = Manual`, update `LastEditedAt`, and avoid duplicates |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Configure manual intake entity mapping and update semantics |
| MODIFY | src/PropelIQ.Api/Modules/Ai/AiAvailabilityService.cs | Expose AI pipeline availability for manual-first fallback activation |
| MODIFY | src/PropelIQ.Api/Program.cs | Register manual intake services and endpoint mappings |

## Implementation Plan
1. Define manual intake DTOs matching the AI intake data model fields.
2. Add load endpoint returning existing intake record in edit mode when present.
3. Add submit endpoint with field validation and descriptive error contract output.
4. Implement create-or-update semantics per appointment to prevent duplicate IntakeRecord creation.
5. Persist `Source = Manual`, `IsConfirmedByPatient = true`, and `LastEditedAt` on edits.
6. Expose AI availability metadata so the frontend can activate manual mode automatically when needed.
7. Ensure no AI sidecar or AI extraction processing is invoked on manual submit.
8. Sequential execution checklist:
   - Add DTOs and manual service.
   - Add load and submit endpoints.
   - Add edit-mode update semantics.
   - Add AI availability metadata contract.
   - Validate no-AI-trigger and duplicate-prevention behavior.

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
│               └── us_031/
│                   └── us_031.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes manual intake and AI intake share the same core IntakeRecord schema.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/ManualIntakeController.cs | Add manual intake load and submit endpoints |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/ManualIntakeService.cs | Implement validation and create-or-update behavior |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ManualIntakeDto.cs | Define manual intake request and response contracts |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/ManualIntakeAvailabilityDto.cs | Define AI availability and active-mode contract |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/IntakeRecordService.cs | Persist manual intake data and update existing records |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Support edit-mode update semantics |
| MODIFY | src/PropelIQ.Api/Modules/Ai/AiAvailabilityService.cs | Publish manual fallback activation state |
| MODIFY | src/PropelIQ.Api/Program.cs | Register manual intake APIs and services |

## External References
- https://learn.microsoft.com/aspnet/core/web-api
- https://learn.microsoft.com/ef/core/saving/basic
- https://learn.microsoft.com/aspnet/core/mvc/models/validation

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Manual intake load returns full structured field set
- [ ] Submit creates IntakeRecord with `Source = Manual` and `IsConfirmedByPatient = true`
- [ ] Missing required fields return descriptive validation errors without clearing valid values
- [ ] Existing submitted intake loads in edit mode and updates `LastEditedAt` without duplicates
- [ ] Manual intake remains available when AI pipeline is unavailable
- [ ] No AI processing is triggered during manual form submit

## Implementation Checklist
- [ ] Add manual intake DTOs matching shared intake schema
- [ ] Add manual intake load and submit endpoints
- [ ] Implement descriptive validation response handling
- [ ] Implement create-or-update semantics per appointment
- [ ] Persist `Source = Manual` and `LastEditedAt` correctly
- [ ] Expose AI availability for manual-first activation
- [ ] Ensure manual submit never invokes AI processing
- [ ] Build and verify end-to-end manual intake behavior
