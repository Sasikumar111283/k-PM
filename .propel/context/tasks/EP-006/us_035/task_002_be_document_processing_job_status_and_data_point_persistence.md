---
title: "Task 002 – Document Processing Job, Status Transitions, and Data Point Persistence"
task_id: "task_002"
story_id: "us_035"
epic: "EP-006"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_035 — AI Document Processing Pipeline (OCR + NLP Extraction)
- **Story Location:** .propel/context/tasks/EP-006/us_035/us_035.md
- **Acceptance Criteria:**
  - AC-1: Hangfire dequeues queued `ClinicalDocument` records and moves them to `Processing`.
  - AC-2: AI sidecar failure is retried and eventually transitions documents to `Failed` with manual-review-required state.
  - AC-3: Successful extraction persists `PatientClinicalDataPoint` records linked to the source document.
  - AC-4: Completed processing updates `ProcessingStatus = Completed` and `ProcessingCompletedAt`, supporting the 10-minute 95th percentile requirement.
  - AC-5: Schema-invalid AI output is discarded safely and does not persist corrupt data.
- **Requirement Tags:** FR-035, AIR-002, TR-005, TR-006, NFR-004, DR-005, DR-006
- **Edge Cases:**
  - If Hangfire exhausts retries because the NLP sidecar is unavailable, the document is marked `Failed` and flagged `Manual Review Required` without creating partial data points.
  - If a document yields no valid structured fields after processing, the document still completes deterministically according to the chosen policy and records an observable processing outcome instead of hanging in `Processing`.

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

> Backend processing orchestration task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| AI Integration | FastAPI sidecar HTTP client | Project standard |
| Observability | Serilog + AuditLog + metrics | 3.x |
| Performance | Processing SLA tracking | NFR-004 |
| Mobile | N/A | N/A |

> Status transitions and data-point persistence must be transactionally safe per document so retries never duplicate extracted facts.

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
Implement the backend orchestration for queued document processing so uploaded clinical PDFs are claimed by Hangfire workers, sent to the AI sidecar, persisted as patient clinical data points, and transitioned through `Queued`, `Processing`, `Completed`, and `Failed` states safely. The worker must respect retry behavior, prevent duplicate persistence across retries, and record enough timing metadata to measure the 10-minute processing SLA.

This task owns Hangfire job execution, state transitions, AI-sidecar integration, persistence of extracted fields, and failure handling for manual review.

## Dependent Tasks
- **EP-006/us_034/task_001** — Mandatory — secure upload and queued `ClinicalDocument` creation.
- **EP-006/us_035/task_001** — Mandatory — AI extraction endpoint and schema-validated output.
- **EP-DATA-I/us_009** — Mandatory — `PatientClinicalDataPoint` schema.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Documents/Jobs/ClinicalDocumentProcessingJob.cs | Hangfire worker for queued document processing |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentProcessingService.cs | Orchestrate sidecar calls, status transitions, and persistence |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentAiClient.cs | HTTP client for FastAPI document processing endpoint |
| CREATE | src/PropelIQ.Api/Modules/Documents/Models/ClinicalDocumentProcessingResultDto.cs | Sidecar response and manual-review contracts |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ProcessingSlaMetricsService.cs | Track elapsed processing time and percentile inputs |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Claim queued records and update processing lifecycle timestamps |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Persist extracted facts idempotently per source document |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Configure unique/idempotency constraints for source-document persistence |
| MODIFY | src/PropelIQ.Api/Program.cs | Register document-processing worker services and HTTP client |

## Implementation Plan
1. Add Hangfire job that claims `Queued` documents and atomically transitions them to `Processing` before sidecar invocation.
2. Call the FastAPI extraction endpoint with secured document access and handle retryable versus terminal failures.
3. Persist returned data points into `PatientClinicalDataPoint` records linked to `SourceDocumentId` and patient identity.
4. Ensure retries are idempotent by replacing or deduplicating prior extracted rows for the same source document before commit.
5. Mark documents `Completed` with `ProcessingCompletedAt` after successful persistence and capture elapsed processing metrics.
6. Mark documents `Failed` and `Manual Review Required` after retry exhaustion or terminal extraction failure.
7. Discard schema-invalid or malformed sidecar output without persisting partial records.
8. Emit structured logs and metrics needed to monitor the 10-minute 95th percentile SLA.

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
│           └── EP-006/
│               └── us_035/
│                   ├── task_001_ai_pdf_ocr_nlp_extraction_and_schema_guardrails.md
│                   └── us_035.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes later stories will expose completed data points in the 360-degree patient view; this task stops at correct persistence and lifecycle tracking.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Documents/Jobs/ClinicalDocumentProcessingJob.cs | Add Hangfire worker for queued documents |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentProcessingService.cs | Implement processing orchestration and status changes |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentAiClient.cs | Add FastAPI sidecar client |
| CREATE | src/PropelIQ.Api/Modules/Documents/Models/ClinicalDocumentProcessingResultDto.cs | Define AI processing response contracts |
| CREATE | src/PropelIQ.Api/Modules/Documents/Services/ProcessingSlaMetricsService.cs | Record processing timing metrics |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Manage document processing state lifecycle |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Persist extracted fields idempotently |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Support source-document idempotency configuration |
| MODIFY | src/PropelIQ.Api/Program.cs | Register processing jobs and sidecar client |

## External References
- https://www.hangfire.io/
- https://learn.microsoft.com/aspnet/core/fundamentals/http-requests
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
- [ ] Queued documents transition to `Processing` when claimed by Hangfire
- [ ] Successful sidecar responses persist `PatientClinicalDataPoint` rows linked to `SourceDocumentId`
- [ ] Retries do not duplicate extracted data points for the same document
- [ ] Retry exhaustion or terminal extraction failure marks document `Failed` and manual-review-required
- [ ] Schema-invalid sidecar responses are discarded without partial persistence
- [ ] Completed documents set `ProcessingCompletedAt` and contribute timing metrics
- [ ] Processing pipeline supports 10-minute 95th percentile observability for standard PDFs

## Implementation Checklist
- [ ] Add Hangfire worker for queued document processing
- [ ] Add AI sidecar client and processing orchestration service
- [ ] Implement atomic status transitions per document
- [ ] Persist extracted data points idempotently by source document
- [ ] Handle retry exhaustion and manual-review-required failures
- [ ] Reject schema-invalid extraction results safely
- [ ] Record processing timing metrics for SLA monitoring
- [ ] Build and verify end-to-end processing lifecycle behavior
