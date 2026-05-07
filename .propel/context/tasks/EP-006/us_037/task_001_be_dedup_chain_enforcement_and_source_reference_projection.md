---
title: "Task 001 – De-Dup Chain Enforcement and Source Reference Projection"
task_id: "task_001"
story_id: "us_037"
epic: "EP-006"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_037 — Clinical Data De-Duplication with Source Reference Retention
- **Story Location:** .propel/context/tasks/EP-006/us_037/us_037.md
- **Acceptance Criteria:**
  - AC-1: Records with similarity `>= 0.92` are collapsed into canonical and duplicate entries using `IsDuplicate` and `MergedIntoDataPointId`.
  - AC-2: Canonical entries expose all contributing source document references for staff traceability.
  - AC-3: New duplicates from later documents point to the same canonical record (maximum merge-chain depth = 1).
  - AC-4: Similarity below threshold keeps records independent with no false merge.
- **Requirement Tags:** FR-037, AIR-003, DR-006
- **Edge Cases:**
  - Records with null embeddings are skipped from automatic dedup and emitted with a pending evaluation marker.
  - Canonical records cannot be deleted through application flow, preserving dedup chain integrity by design.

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

> Backend deduplication semantics and source-reference projection task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL + pgvector | PostgreSQL 16 |
| Background Jobs | Hangfire | 1.8+ |
| AI Integration | Similarity service contract from us_036 | Project standard |
| Observability | Serilog + metrics | 3.x |
| Mobile | N/A | N/A |

> Dedup chain rules must remain idempotent across reruns and never create pointer chains deeper than one hop.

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
Implement backend deduplication enforcement for the 360-degree patient dataset so canonical records remain stable, duplicates point directly to canonical entries, and all source-document references can be projected for staff review. The implementation must enforce threshold behavior, skip null-embedding records safely, and prevent chain-depth growth when additional matching records arrive.

This task owns dedup chain invariants, source-reference projection contracts, and low-risk rerun behavior.

## Dependent Tasks
- **EP-006/us_036/task_001** — Mandatory — similarity scoring and duplicate classification support.
- **EP-006/us_036/task_002** — Mandatory — aggregation baseline and profile refresh flow.
- **EP-DATA-I/us_009** — Mandatory — `PatientClinicalDataPoint` dedup fields and embedding persistence.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDeduplicationService.cs | Enforce canonical selection and duplicate pointer rules |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/ClinicalDedupResultDto.cs | Canonical, duplicate, and source-reference projection contract |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalSourceReferenceProjectionService.cs | Build canonical-to-source-doc reference view |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Jobs/ClinicalDataAggregationJob.cs | Apply dedup-chain-depth constraints during reruns |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Persist duplicate flags, canonical pointers, and pending dedup marker |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDataAggregationService.cs | Route below-threshold records as distinct entries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Configure dedup pointer integrity and relevant indexes |
| MODIFY | src/PropelIQ.Api/Program.cs | Register dedup and source-reference services |

## Implementation Plan
1. Resolve candidate records by patient, category, and field name, then apply similarity threshold decisions from the us_036 similarity contract.
2. For duplicate matches (`>= 0.92`), choose or retain canonical record deterministically and set duplicate record pointers.
3. Enforce chain-depth rule so all duplicates point directly to canonical record, never to another duplicate.
4. Preserve existing canonical assignment when new matching records arrive from additional documents.
5. Keep below-threshold records independent and prevent false merge writes.
6. Skip null-embedding records from dedup decisions and mark them as dedup-pending for UI consumption.
7. Project canonical records with full contributing source-document references for SCR-017 retrieval.
8. Ensure reruns are idempotent and do not drift pointer topology.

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
│           └── EP-006/
│               └── us_037/
│                   └── us_037.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-017 API contracts already expose data-point cards and this story extends their dedup traceability payload.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDeduplicationService.cs | Add canonical/duplicate merge decision service |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/ClinicalDedupResultDto.cs | Define dedup result and source reference contract |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalSourceReferenceProjectionService.cs | Build source-document reference projection for canonical items |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Jobs/ClinicalDataAggregationJob.cs | Apply chain-depth and rerun-safe dedup execution |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Persist dedup flags and pending dedup markers |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDataAggregationService.cs | Preserve distinct records below threshold |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Enforce dedup pointer integrity mappings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register dedup pipeline services |

## External References
- https://github.com/pgvector/pgvector
- https://learn.microsoft.com/ef/core/modeling/
- https://www.hangfire.io/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Similarity `>= 0.92` marks one canonical and one duplicate with correct `MergedIntoDataPointId`
- [ ] Similarity `< 0.92` keeps records independent with no merge pointer updates
- [ ] Third matching record points to original canonical record (chain depth remains 1)
- [ ] Canonical payload includes all contributing source document references
- [ ] Null-embedding records are skipped and marked as dedup-pending
- [ ] Rerunning dedup does not alter established canonical pointers unexpectedly

## Implementation Checklist
- [ ] Add deduplication enforcement service
- [ ] Add source-reference projection service
- [ ] Enforce one-hop canonical pointer topology
- [ ] Preserve canonical assignment during later merges
- [ ] Skip null embeddings with pending marker output
- [ ] Keep below-threshold records distinct
- [ ] Ensure dedup reruns are idempotent
- [ ] Build and verify dedup chain behavior
