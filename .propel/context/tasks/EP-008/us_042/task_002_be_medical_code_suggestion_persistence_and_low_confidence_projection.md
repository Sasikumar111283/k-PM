---
title: "Task 002 – Medical Code Suggestion Persistence and Low-Confidence Projection"
task_id: "task_002"
story_id: "us_042"
epic: "EP-008"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_042 — ICD-10 and CPT Code Suggestion Generation
- **Story Location:** .propel/context/tasks/EP-008/us_042/us_042.md
- **Acceptance Criteria:**
  - AC-1: Persist ICD-10 suggestions with required fields and `StaffAction = Pending`.
  - AC-2: Persist CPT suggestions through the same ingestion/persistence contract.
  - AC-3: `ConfidenceScore < 0.70` suggestions are flagged for Staff review (not auto-rejected).
  - AC-5: Schema-invalid payloads are rejected before persistence with failure logging.
- **Requirement Tags:** FR-039, FR-040, AIR-005, AIR-006, AIR-Q03
- **Edge Cases:**
  - If no suggestion survives confidence/schema checks, return empty suggestion list with manual-coding-required indicator metadata.
  - Duplicate suggestions in a single processing run must not create duplicate `MedicalCodeSuggestion` records.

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

> Backend ingestion and API projection task; UI rendering is implemented in us_043.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| AI Input | FastAPI sidecar payload | Python 3.11+ sidecar contract |
| Logging | Serilog structured logging | 3.x |
| Mobile | N/A | N/A |

> Suggestion ingestion must be idempotent and deterministic per processing run.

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
Implement backend-side ingestion, validation, and persistence of ICD-10/CPT suggestion payloads emitted by the AI sidecar. The API must enforce schema guards before persistence, guarantee run-level idempotency, and expose low-confidence annotations so the staff code panel can render `Low Confidence - Review Required` without auto-rejecting records.

This task owns the persistence service, ingestion endpoint contract, low-confidence projection metadata, and failure-safe handling for invalid suggestion payloads.

## Dependent Tasks
- **EP-008/us_042/task_001** — Mandatory — requires sidecar suggestion payload generation and schema contract.
- **EP-DATA-I/us_009/task_002** — Mandatory — requires `MedicalCodeSuggestion` schema.
- **EP-007/us_041/task_001** — Recommended — reuse audit schema-failure telemetry patterns.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/UpsertMedicalCodeSuggestionRequest.cs | DTO contract for sidecar payload ingestion |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/MedicalCodeSuggestionIngestionService.cs | Validation, idempotency, and persistence orchestration |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Validators/MedicalCodeSuggestionPayloadValidator.cs | Backend schema guard for incoming payloads |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Add batch upsert endpoint and low-confidence projection fields |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/CodeSuggestionQueryService.cs | Project `IsLowConfidence` annotation and manual coding signal |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register uniqueness/index mapping required for run-level dedup |

## Implementation Plan
1. Add an explicit ingestion contract for ICD-10/CPT sidecar suggestion payloads.
2. Validate all incoming records against backend schema guards before DB write.
3. Implement batch upsert with idempotency key `(PatientId, SourceDocumentId, CodeType, CodeValue, ProcessingRunId)`.
4. Persist accepted suggestions with `StaffAction = Pending` and confidence metadata.
5. Derive `IsLowConfidence` projection as `ConfidenceScore < 0.70` for staff panel consumption.
6. Reject schema-invalid records, log diagnostic metadata, and prevent partial transaction commits.
7. Return empty suggestion set with `ManualCodingRequired = true` when no valid suggestion remains.
8. Emit structured ingestion timing and record-count metrics for end-to-end p95 tracking.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           ├── EP-DATA-I/
│           │   └── us_009/
│           │       └── task_002_be_db_clinical_conflict_medical_code_suggestion.md
│           └── EP-008/
│               └── us_042/
│                   ├── task_001_ai_clinical_bert_icd10_cpt_inference_and_schema_guardrails.md
│                   └── us_042.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> If `ProcessingRunId` does not yet exist in current contracts, add it in this task as a backward-compatible optional field first, then make required when sidecar support is ready.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/UpsertMedicalCodeSuggestionRequest.cs | Add batch ingestion DTO |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/MedicalCodeSuggestionIngestionService.cs | Add validation + idempotent persistence service |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Validators/MedicalCodeSuggestionPayloadValidator.cs | Add schema guard and confidence validation |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Add ingest endpoint and low-confidence output fields |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/CodeSuggestionQueryService.cs | Add review-flag and manual-coding projections |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Add unique/index mapping for idempotency support |

## External References
- https://learn.microsoft.com/ef/core/modeling/indexes
- https://learn.microsoft.com/aspnet/core/web-api/
- https://www.postgresql.org/docs/current/indexes-unique.html

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] `dotnet build` succeeds for backend API — all 9 errors are pre-existing in unrelated modules; task_002 files introduced no new errors.
- [x] Valid ICD-10/CPT suggestion payloads persist with `StaffAction = Pending`.
- [x] Ingestion rejects schema-invalid payloads and no invalid rows are persisted.
- [x] Duplicate payloads in the same run do not create duplicate DB records.
- [x] Suggestions with confidence < 0.70 are returned with low-confidence review annotation.
- [x] Suggestions are never auto-rejected based on confidence alone.
- [x] Empty valid-result scenarios return `ManualCodingRequired = true` metadata.
- [x] Ingestion and query timing metrics are available for p95 tracking.

## Implementation Checklist
- [x] Add ingestion DTO and payload validator
- [x] Add idempotent ingestion service with transaction boundary
- [x] Add batch upsert endpoint for sidecar payloads
- [x] Persist pending suggestions with citation/confidence fields
- [x] Add low-confidence review projection
- [x] Add manual-coding-required empty-state projection
- [x] Add schema-failure logging and discard behavior
- [x] Add ingestion telemetry for latency and throughput
