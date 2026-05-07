---
title: "Task 002 – Multi-Document Aggregation and Profile Refresh"
task_id: "task_002"
story_id: "us_036"
epic: "EP-006"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_036 — Multi-Document Clinical Data Aggregation
- **Story Location:** .propel/context/tasks/EP-006/us_036/us_036.md
- **Acceptance Criteria:**
  - AC-1: Data points from multiple processed documents are merged into one unified patient profile grouped by category.
  - AC-2: Duplicate records are collapsed while preserving canonical record selection, duplicate flags, and source-document traceability.
  - AC-3: Most recent values are surfaced as primary while historical values remain retained by document date.
  - AC-4: The next 360-degree patient view request reflects aggregated, de-duplicated data without stale per-document presentation.
- **Requirement Tags:** FR-036, AIR-003, DR-006
- **Edge Cases:**
  - Near-threshold possible duplicates remain unmerged and are labeled for future review rather than auto-collapsed.
  - Profiles with more than 1,000 data points are processed in 100-record chunks per Hangfire iteration and logged at INFO when bulk processing extends beyond the normal target window.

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

> Backend aggregation and refresh task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL + pgvector | PostgreSQL 16 |
| Background Jobs | Hangfire | 1.8+ |
| AI Integration | FastAPI similarity-scoring endpoint | Project standard |
| Caching | 360-view cache invalidation / refresh hooks | Project standard |
| Observability | Serilog + metrics | 3.x |
| Mobile | N/A | N/A |

> Aggregation reruns must be idempotent so new documents can be folded into the profile without corrupting prior canonical chains.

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
Implement the backend aggregation pipeline so processed clinical data points from multiple documents are consolidated into a single patient profile, duplicates are marked and linked to canonical records, historical values are retained by document date, and downstream 360-degree patient view reads see the refreshed aggregated state immediately after processing. The pipeline must process large profiles in chunks, preserve traceability to source documents, and avoid stale read behavior.

This task owns Hangfire aggregation orchestration, canonical record selection, duplicate marking, historical ordering, and profile refresh invalidation.

## Dependent Tasks
- **EP-006/us_035/task_002** — Mandatory — persisted `PatientClinicalDataPoint` records from document processing.
- **EP-006/us_036/task_001** — Mandatory — semantic similarity scoring and duplicate classification contract.
- **EP-DATA-I/us_009** — Mandatory — `PatientClinicalDataPoint` duplicate-chain fields and pgvector column.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Jobs/ClinicalDataAggregationJob.cs | Hangfire worker for multi-document profile aggregation |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDataAggregationService.cs | Group-by-category aggregation and canonical selection logic |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalSimilarityClient.cs | HTTP client for similarity scoring requests |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/AggregatedClinicalProfileDto.cs | Aggregation result and refresh contract |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientProfileRefreshService.cs | Invalidate or refresh cached 360-degree view state |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Update duplicate flags, canonical links, and historical ordering |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentProcessingService.cs | Trigger aggregation after new document extraction persists |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Configure aggregation query support and duplicate-chain mappings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register aggregation worker and similarity client |

## Implementation Plan
1. Trigger aggregation whenever a patient has two or more processed clinical documents or newly added extracted data points.
2. Load candidate `PatientClinicalDataPoint` records in category-based batches and process large profiles in 100-record chunks.
3. Call the similarity-scoring service to detect duplicates and possible duplicates across documents.
4. Select canonical records using recency and traceability rules, surfacing the most recent value as primary while retaining historical entries.
5. Mark merged records with `IsDuplicate = true` and set `MergedIntoDataPointId` to the retained canonical record.
6. Preserve source-document traceability for canonical and duplicate-linked records during aggregation reruns.
7. Leave possible duplicates unmerged and annotate them for future review workflows.
8. Invalidate or rebuild the 360-degree patient profile read model so the next request reflects aggregated state without stale per-document output.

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
│               └── us_036/
│                   ├── task_001_ai_semantic_similarity_embedding_and_duplicate_scoring.md
│                   └── us_036.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes later stories will render the aggregated output in the Staff 360-degree patient view; this task ends at correct backend consolidation and refresh behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Jobs/ClinicalDataAggregationJob.cs | Add aggregation worker for multi-document profiles |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDataAggregationService.cs | Implement grouping, canonical selection, and merge logic |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalSimilarityClient.cs | Add similarity scoring client |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/AggregatedClinicalProfileDto.cs | Define aggregation result contract |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientProfileRefreshService.cs | Refresh or invalidate 360-view state |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Update duplicate flags and historical ordering |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentProcessingService.cs | Trigger aggregation after extraction persistence |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Support duplicate-chain and aggregation query configuration |
| MODIFY | src/PropelIQ.Api/Program.cs | Register aggregation services and worker |

## External References
- https://www.hangfire.io/
- https://github.com/pgvector/pgvector
- https://learn.microsoft.com/ef/core/querying/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Multi-document data points are grouped into a unified patient profile by category
- [ ] Similarity-scored duplicates are linked with `IsDuplicate` and `MergedIntoDataPointId`
- [ ] Most recent values are surfaced as primary while historical values remain queryable by date
- [ ] Possible duplicates remain unmerged and are labeled for future review
- [ ] Profiles over 1,000 data points process in 100-record chunks without data loss
- [ ] Aggregation reruns remain idempotent for newly processed documents
- [ ] The next 360-degree view request reflects refreshed aggregated state without stale per-document output

## Implementation Checklist
- [ ] Add Hangfire aggregation worker
- [ ] Implement category grouping and chunked profile processing
- [ ] Integrate similarity-scoring service for duplicate detection
- [ ] Implement canonical selection and historical value retention
- [ ] Mark duplicate chains with `MergedIntoDataPointId`
- [ ] Leave possible duplicates unmerged for future review
- [ ] Refresh or invalidate 360-degree patient profile state
- [ ] Build and verify end-to-end aggregation behavior
