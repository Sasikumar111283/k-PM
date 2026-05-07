---
title: "Task 001 – Conflict Detection Pipeline and Acknowledgement API"
task_id: "task_001"
story_id: "us_039"
epic: "EP-007"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_039 — Critical Conflict Detection and Alert Surfacing
- **Story Location:** .propel/context/tasks/EP-007/us_039/us_039.md
- **Acceptance Criteria:**
  - AC-1: Post-aggregation conflict detection checks medication interactions using locally cached OpenFDA/RxNorm interaction data with no PHI sent externally.
  - AC-2: Medication conflicts persist `ClinicalConflict` entries with `ConflictType = MedicationInteraction`, severity classification, and both implicated data-point IDs.
  - AC-3: Diagnosis contradictions persist `ClinicalConflict` entries with `ConflictType = DiagnosisContradiction`, severity classification, and both implicated data-point IDs.
  - AC-5: Staff acknowledgement endpoint sets `IsAcknowledged = true` and `AcknowledgedBy` to the acting staff user.
- **Requirement Tags:** FR-038, AIR-004, DR-007
- **Edge Cases:**
  - If OpenFDA/RxNorm cache is not loaded, conflict checks are deferred and records are queued for re-evaluation with warning telemetry.
  - If data points are later corrected or removed, phase-1 behavior retains existing conflict records and relies on acknowledgement flow instead of automatic retraction.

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

> Backend conflict detection and acknowledgement task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Jobs | Hangfire | 1.8+ |
| Clinical Dataset | OpenFDA/RxNorm local cache | Current open dataset |
| Observability | Serilog + metrics | 3.x |
| Security | Internal-only PHI handling | AIR-S01 |
| Mobile | N/A | N/A |

> Conflict detection logic should be deterministic rule and lookup flow; no generative model calls are required for AIR-004.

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
Implement the backend conflict pipeline so aggregated clinical data points are evaluated for medication interactions and diagnosis contradictions, persisted as `ClinicalConflict` entities with severity and source linkage, and exposed through acknowledgement-ready APIs. The service must use local interaction datasets, defer safely when lookup data is unavailable, and preserve immutable traceability for implicated data points.

This task owns conflict detection orchestration, persistence semantics, severity classification, dataset-readiness deferral, and explicit acknowledgement mutation endpoints.

## Dependent Tasks
- **EP-006/us_036/task_002** — Mandatory — aggregated patient clinical data feed.
- **EP-DATA-I/us_009** — Mandatory — `ClinicalConflict` schema and data-point relationships.
- **EP-007/us_038/task_001** — Recommended — SCR-017 projection contracts consuming conflict data.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Jobs/ClinicalConflictDetectionJob.cs | Hangfire conflict detection job post-aggregation |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Services/ClinicalConflictDetectionService.cs | Rule/lookup detection for medication and diagnosis conflicts |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Services/DrugInteractionLookupService.cs | Local OpenFDA/RxNorm interaction lookup adapter |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Controllers/ClinicalConflictController.cs | Conflict read and acknowledge endpoints |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Models/ClinicalConflictDto.cs | Conflict payload including implicated data-point citations |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDataAggregationService.cs | Trigger conflict pipeline after aggregation completion |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Configure conflict entity mappings and indexes |
| MODIFY | src/PropelIQ.Api/Program.cs | Register conflict pipeline services and routes |

## Implementation Plan
1. Trigger conflict detection after aggregation updates for a patient profile.
2. Evaluate medication pairs against locally cached interaction dataset and classify severity.
3. Evaluate diagnosis pairs against contradiction ruleset and classify severity.
4. Persist each detected conflict with both data-point IDs and conflict metadata.
5. Ensure idempotent reruns avoid duplicate conflict rows for same patient and pair.
6. Defer checks when interaction cache is unavailable and enqueue re-evaluation.
7. Add acknowledgement endpoint to update `IsAcknowledged` and `AcknowledgedBy`.
8. Log dataset availability and conflict detection outcomes with PHI-safe telemetry.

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
│           └── EP-007/
│               └── us_039/
│                   └── us_039.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes conflict rendering on SCR-017 is handled by a separate frontend task consuming these APIs.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Jobs/ClinicalConflictDetectionJob.cs | Add scheduled conflict detection worker |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Services/ClinicalConflictDetectionService.cs | Implement conflict detection orchestration |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Services/DrugInteractionLookupService.cs | Add local interaction dataset lookup |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Controllers/ClinicalConflictController.cs | Add conflict query and acknowledge APIs |
| CREATE | src/PropelIQ.Api/Modules/ClinicalConflicts/Models/ClinicalConflictDto.cs | Define API contract for conflict alerts and citations |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/ClinicalDataAggregationService.cs | Trigger conflict pipeline after profile refresh |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Configure conflict mappings and indexes |
| MODIFY | src/PropelIQ.Api/Program.cs | Register conflict services, jobs, and routes |

## External References
- https://open.fda.gov/apis/
- https://www.nlm.nih.gov/research/umls/rxnorm/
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
- [ ] Medication interaction conflicts are detected using local dataset only
- [ ] Diagnosis contradiction conflicts are detected and persisted with both data-point IDs
- [ ] Conflict severity is classified as Critical or High per configured rules
- [ ] Dataset-unavailable state defers evaluation and queues recheck without crashing
- [ ] Conflict records are idempotent across reruns for identical pairs
- [ ] Acknowledge endpoint sets `IsAcknowledged` and `AcknowledgedBy` correctly
- [ ] No PHI is transmitted to external APIs during conflict detection flow

## Implementation Checklist
- [ ] Add conflict detection job and orchestration service
- [ ] Integrate local drug interaction lookup cache
- [ ] Implement diagnosis contradiction rule checks
- [ ] Persist conflict records with implicated data-point IDs
- [ ] Implement dataset-readiness deferral and re-evaluation queueing
- [ ] Add conflict acknowledgement API mutation
- [ ] Add PHI-safe operational logging
- [ ] Build and verify conflict lifecycle end to end
