---
title: "Task 003 – MedicalCodeSuggestion Idempotency Indexes and Pipeline SLO Metrics"
task_id: "task_003"
story_id: "us_042"
epic: "EP-008"
layer: "Database"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-07"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_042 — ICD-10 and CPT Code Suggestion Generation
- **Story Location:** .propel/context/tasks/EP-008/us_042/us_042.md
- **Acceptance Criteria:**
  - AC-1 and AC-2: Suggestion persistence must be reliable for ICD-10 and CPT records.
  - AC-4: Full OCR -> NLP -> code-suggestion path must meet 10-minute p95 SLO.
  - AC-5: Invalid payloads are discarded and logged; no corrupt suggestion rows.
- **Requirement Tags:** FR-039, FR-040, AIR-Q02, AIR-Q03, DR-008
- **Edge Cases:**
  - Duplicate suggestions in a single processing run should be blocked at persistence boundary.
  - High-volume processing should not degrade staff query latency for pending suggestions.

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

> Data integrity and performance instrumentation task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Database | PostgreSQL | 16 |
| ORM/Migrations | EF Core Migrations | 8.x |
| Backend Runtime | ASP.NET Core API | .NET 8 LTS |
| Background Jobs | Hangfire | 1.8+ |
| Observability | Serilog + SQL query metrics | 3.x |
| Mobile | N/A | N/A |

> Index and metric design must preserve write throughput while keeping staff query paths efficient.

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
Implement database-level safeguards and observability support for medical code suggestion generation. This includes uniqueness constraints that enforce run-level idempotency, query indexes that keep pending suggestion retrieval performant, and a persisted metric trail required to calculate document-to-suggestion p95 completion time for AC-4.

This task owns migration scripts, index strategy, and pipeline-SLO metric persistence design.

## Dependent Tasks
- **EP-DATA-I/us_009/task_002** — Mandatory — baseline `MedicalCodeSuggestion` entity/table.
- **EP-008/us_042/task_002** — Mandatory — backend contract for `ProcessingRunId` and ingestion telemetry.
- **EP-TECH/us_005/task_002** — Recommended — established EF Core migration pipeline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Infrastructure/Data/Migrations/202605070001_AddMedicalCodeSuggestionRunIdAndIndexes.cs | Add idempotency key support and indexes |
| CREATE | src/PropelIQ.Api/Infrastructure/Data/Migrations/202605070002_AddAiPipelineSloMetricTable.cs | Add table for upload-to-suggestion completion metrics |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/MedicalCodeSuggestionConfiguration.cs | Map `ProcessingRunId` and index definitions |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register metric entity and migration model updates |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/AiPipelineSloMetric.cs | Persist per-document stage timing and success/failure status |

## Implementation Plan
1. Add `ProcessingRunId` (UUID) to `MedicalCodeSuggestions` for run-level dedup boundary.
2. Add composite unique index on `(PatientId, SourceDocumentId, CodeType, CodeValue, ProcessingRunId)`.
3. Add query index for staff review path `(PatientId, StaffAction, ConfidenceScore DESC, ReviewedAt)`.
4. Add persisted `AiPipelineSloMetric` table capturing upload timestamp, suggestion-ready timestamp, and stage durations.
5. Ensure failed/schema-invalid runs still emit metric rows with failure reason (without invalid suggestion insert).
6. Add migration rollback paths and verify backward-compatible deployment behavior.
7. Validate index selectivity and write overhead with representative insert/query plans.
8. Expose SQL-ready fields for p95 computation over rolling windows.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           ├── EP-DATA-I/
│           │   └── us_009/
│           │       └── task_002_be_db_clinical_conflict_medical_code_suggestion.md
│           └── EP-008/
│               └── us_042/
│                   ├── task_001_ai_clinical_bert_icd10_cpt_inference_and_schema_guardrails.md
│                   ├── task_002_be_medical_code_suggestion_persistence_and_low_confidence_projection.md
│                   └── us_042.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Migration identifiers should be generated by `dotnet ef` and kept monotonic with repository migration history.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Infrastructure/Data/Migrations/202605070001_AddMedicalCodeSuggestionRunIdAndIndexes.cs | Add run-id column and idempotency/query indexes |
| CREATE | src/PropelIQ.Api/Infrastructure/Data/Migrations/202605070002_AddAiPipelineSloMetricTable.cs | Add SLO metric persistence table |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/MedicalCodeSuggestionConfiguration.cs | Add run-id mapping and index configuration |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register SLO metric entity mapping |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/AiPipelineSloMetric.cs | Define upload-to-suggestion timing entity |

## External References
- https://www.postgresql.org/docs/current/indexes.html
- https://www.postgresql.org/docs/current/functions-window.html
- https://learn.microsoft.com/ef/core/managing-schemas/migrations/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet ef migrations add AddMedicalCodeSuggestionRunIdAndIndexes
dotnet ef migrations add AddAiPipelineSloMetricTable
dotnet build
```

## Implementation Validation Strategy
- [ ] Migrations apply cleanly on PostgreSQL 16.
- [ ] Composite unique index blocks duplicate suggestions within same run.
- [ ] Pending suggestion query path uses planned indexes.
- [ ] Invalid payload scenarios emit failure metric rows without suggestion row insertion.
- [ ] p95 upload-to-suggestion duration can be computed from persisted metric table.
- [ ] Migration rollback returns schema to pre-change state without orphaned constraints.
- [ ] Staff query latency remains within acceptable bounds under representative load.
- [ ] No data-loss paths introduced for successful suggestion records.

## Implementation Checklist
- [ ] Add `ProcessingRunId` migration and composite unique index
- [ ] Add staff-query optimization index for pending suggestions
- [ ] Add `AiPipelineSloMetric` entity and migration
- [ ] Wire new mappings in DbContext and EF configuration
- [ ] Persist failure-aware pipeline timing records
- [ ] Verify migration apply/rollback behavior
- [ ] Validate dedup enforcement in integration scenario
- [ ] Validate p95 metric query outputs
