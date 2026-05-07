---
title: "Task 001 – Intake Self-Service Edit and Audit Logging"
task_id: "task_001"
story_id: "us_033"
epic: "EP-005"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_033 — Patient Self-Service Intake Edit Post-Submission
- **Story Location:** .propel/context/tasks/EP-005/us_033/us_033.md
- **Acceptance Criteria:**
  - AC-1: Submitted IntakeRecord loads in edit-ready form with current values.
  - AC-2: Updates persist changed fields, keep `Source` unchanged, update `LastEditedAt`, and support success feedback contract.
  - AC-3: Invalid updates return field-level validation errors without destructive value loss.
  - AC-4: Every successful edit writes append-only AuditLog entry with actor, action, entity, timestamp, and source IP.
- **Requirement Tags:** FR-020, DR-004, DR-009
- **Edge Cases:**
  - If no IntakeRecord exists, API should return state supporting `Start Intake` rather than edit mode.
  - Significant patient edits overwrite prior values in Phase 1 without staff lock semantics.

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

> Backend edit and audit behavior task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog + AuditLog | 3.x |
| Compliance | Append-only AuditLog model | DR-009 |
| Mobile | N/A | N/A |

> Source attribution must remain immutable across patient edits.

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
Implement patient self-service intake editing so an existing IntakeRecord can be loaded, updated, and audited without staff intervention. The backend must preserve the original intake `Source`, update mutable fields and `LastEditedAt`, return field-level validation errors, and write immutable audit entries for each successful patient edit.

This task owns edit-mode retrieval, update semantics, validation responses, and audit logging.

## Dependent Tasks
- **EP-005/us_030/task_002** — Recommended — shared intake persistence patterns.
- **EP-005/us_031/task_001** — Mandatory — manual intake load and existing record behavior.
- **EP-DATA-I/us_008** — Mandatory — IntakeRecord schema.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/IntakeEditController.cs | Endpoints for loading and saving submitted intake edits |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/IntakeEditService.cs | Update orchestration preserving source and edit semantics |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/IntakeEditDto.cs | Edit-mode request and response contracts |
| CREATE | src/PropelIQ.Api/Modules/Audit/Models/IntakeAuditContext.cs | Structured audit payload for intake edit updates |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/IntakeRecordService.cs | Apply edits, preserve `Source`, and update `LastEditedAt` |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Insert append-only UPDATE entries for patient intake edits |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Ensure IntakeRecord/AuditLog mappings support edit and audit writes |
| MODIFY | src/PropelIQ.Api/Program.cs | Register intake edit services and routes |

## Implementation Plan
1. Add endpoint to load submitted intake into edit mode with current values.
2. Add update endpoint with field-level validation contract support.
3. Preserve immutable fields such as `Source` while updating editable intake content and `LastEditedAt`.
4. Return no-record state when intake has not been started so the UI can show `Start Intake` instead of edit mode.
5. Write append-only AuditLog entry with patient actor and source IP on every successful edit.
6. Keep update flow idempotent and free of duplicate audit or duplicate intake record creation.
7. Maintain compatibility with both AI-sourced and manual-sourced submitted intake records.
8. Sequential execution checklist:
   - Add edit DTOs and service.
   - Add load and save endpoints.
   - Add source-preserving update logic.
   - Add audit logging.
   - Validate no-record and validation-error behaviors.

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
│               └── us_033/
│                   └── us_033.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes submitted intake records already exist from AI or manual intake stories.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Intake/Controllers/IntakeEditController.cs | Add intake edit load and save endpoints |
| CREATE | src/PropelIQ.Api/Modules/Intake/Services/IntakeEditService.cs | Implement edit orchestration and validation handling |
| CREATE | src/PropelIQ.Api/Modules/Intake/Models/IntakeEditDto.cs | Define submitted intake edit contracts |
| CREATE | src/PropelIQ.Api/Modules/Audit/Models/IntakeAuditContext.cs | Define audit payload for intake updates |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/IntakeRecordService.cs | Update existing intake while preserving source |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Insert append-only update audit entries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Support edit and audit persistence mappings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register intake edit services and routes |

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
- [ ] Submitted IntakeRecord loads with current values in edit mode
- [ ] Save updates fields and `LastEditedAt` while preserving original `Source`
- [ ] Invalid fields return inline-compatible validation errors
- [ ] No-record state supports `Start Intake` path instead of edit mode
- [ ] Successful edit writes append-only AuditLog entry with required fields
- [ ] No duplicate IntakeRecord is created during edit flow

## Implementation Checklist
- [ ] Add intake edit load and save contracts
- [ ] Implement submitted intake edit service
- [ ] Preserve original source while updating editable fields
- [ ] Update `LastEditedAt` on successful save
- [ ] Add append-only audit logging for UPDATE action
- [ ] Return no-record state for non-started intake
- [ ] Avoid duplicate record creation during edit flow
- [ ] Build and verify end-to-end self-service edit behavior
