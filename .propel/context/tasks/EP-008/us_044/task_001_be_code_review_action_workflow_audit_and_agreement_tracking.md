---
title: "Task 001 – Code Review Action Workflow, Audit, and Agreement Tracking"
task_id: "task_001"
story_id: "us_044"
epic: "EP-008"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_044 — Staff Code Accept/Reject/Substitute Workflow
- **Story Location:** .propel/context/tasks/EP-008/us_044/us_044.md
- **Acceptance Criteria:**
  - AC-1: Accept action sets `StaffAction = Accepted`, stamps `ReviewedBy` and `ReviewedAt`, and adds code to verified coding record.
  - AC-2: Reject action sets `StaffAction = Rejected`, does not add code to verified record, and supports optional reason capture.
  - AC-3: Substitute action sets `StaffAction = Substituted`, stores `StaffSubstituteCode`, writes substitute code to verified record, and retains original suggestion for agreement analysis.
  - AC-4: Every completed review action writes immutable `AuditLog` UPDATE entry with actor, entity, entityId, action value, and timestamp.
- **Requirement Tags:** FR-041, FR-042
- **Edge Cases:**
  - Accept on already accepted suggestion is idempotent (no-op, no duplicate verified record write, no duplicate audit event).
  - Substitute accepts free-text code in Phase 1 (no online ICD/CPT validation gate).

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

> Backend action-state transition and persistence task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Jobs/Telemetry | Hangfire + Serilog | 1.8+ / 3.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | N/A |

> Review-action endpoints must remain deterministic and idempotent under retries.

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
Implement backend review-action handling for medical code suggestions so Staff can accept, reject, or substitute each pending suggestion while preserving auditable state transitions and agreement-rate traceability. The service must update `MedicalCodeSuggestion` fields atomically, write verified coding records using accepted/substituted values, and enforce idempotent behavior to prevent duplicate writes.

This task owns action mutation endpoints, verified-record persistence routing, optional reject reason capture, and immutable audit logging.

## Dependent Tasks
- **EP-008/us_043/task_001** — Mandatory — requires trust-first citation-ready suggestion contracts.
- **EP-008/us_042/task_002** — Mandatory — requires persisted pending `MedicalCodeSuggestion` records.
- **EP-DATA-I/us_009/task_002** — Mandatory — requires `MedicalCodeSuggestion` and related coding entities.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/ReviewMedicalCodeSuggestionRequest.cs | Action request DTO for accept/reject/substitute workflow |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/MedicalCodeSuggestionReviewService.cs | State transition orchestration, idempotency handling, and verified-record writes |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Validators/ReviewMedicalCodeSuggestionValidator.cs | Validates action payload and substitute/reject optional fields |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Add PATCH action endpoint(s) for review transitions |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/AgreementRateService.cs | Include substitute vs accepted outcomes in agreement-rate session metrics |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Append immutable UPDATE audit entries for review actions |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Map optional reject reason/substitute fields and transition indexes |

## Implementation Plan
1. Add review-action request contract supporting `Accepted`, `Rejected`, and `Substituted` transitions.
2. Implement transactional transition service that updates `StaffAction`, `ReviewedBy`, and `ReviewedAt` consistently.
3. Route accepted/substituted outcomes into verified coding record persistence with correct code source.
4. Keep rejected outcomes out of verified coding record while allowing optional reason persistence.
5. Enforce idempotent accept behavior for already accepted suggestions to prevent duplicate verified writes and duplicate audits.
6. Preserve original AI suggestion when substituted so agreement analysis can compare original vs staff-selected code.
7. Emit immutable `AuditLog` UPDATE entries containing actor, entity, entityId, action, and timestamp.
8. Update agreement-rate aggregation so accepted-without-modification and substituted paths are measured correctly.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   ├── design.md
│       │   └── models.md
│       └── tasks/
│           └── EP-008/
│               ├── us_042/
│               │   ├── task_001_ai_clinical_bert_icd10_cpt_inference_and_schema_guardrails.md
│               │   ├── task_002_be_medical_code_suggestion_persistence_and_low_confidence_projection.md
│               │   └── task_003_db_medical_code_suggestion_idempotency_indexes_and_pipeline_slo_metrics.md
│               ├── us_043/
│               │   ├── task_001_be_code_suggestion_citation_projection_and_review_contracts.md
│               │   └── task_002_fe_scr018_trust_first_citation_layout_and_loading_states.md
│               └── us_044/
│                   └── us_044.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> This task builds on existing trust-first projection and suggestion ingestion from us_042/us_043.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/ReviewMedicalCodeSuggestionRequest.cs | Add action-state mutation request model |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/MedicalCodeSuggestionReviewService.cs | Implement accept/reject/substitute state machine and verified record routing |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Validators/ReviewMedicalCodeSuggestionValidator.cs | Add action payload validation |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Expose review action endpoint |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/AgreementRateService.cs | Track accepted vs substituted outcomes in session metric |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add immutable review action audit events |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register mapping/index updates for review workflow fields |

## External References
- https://learn.microsoft.com/aspnet/core/web-api/
- https://learn.microsoft.com/ef/core/saving/transactions
- https://learn.microsoft.com/ef/core/saving/concurrency

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] `dotnet build` succeeds for backend API (zero new errors; 9 pre-existing in unrelated modules unchanged).
- [x] Accept action updates review fields and adds code to verified record (StaffAction = Accepted, ReviewedBy, ReviewedAt stamped).
- [x] Reject action updates state and does not insert verified coding row.
- [x] Substitute action stores substitute code and retains original suggestion for analysis.
- [x] Audit log entries are written for each completed review action via IAuditService (AuditAction.Update, AdditionalContext includes StaffAction).
- [x] Re-accept on already accepted suggestion is idempotent and does not duplicate writes/audits.
- [x] Agreement-rate metrics reflect accepted vs substituted outcomes (AgreementRateService, FR-042).

## Implementation Checklist
- [x] Add review action DTO and validator
- [x] Implement transactional accept/reject/substitute service
- [x] Add verified coding record routing logic
- [x] Add optional reject reason handling
- [x] Add idempotent accept no-op guard
- [x] Add immutable audit log events for review actions
- [x] Update agreement-rate service for substitution analysis
- [x] Validate endpoint behavior and data consistency
