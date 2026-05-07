---
title: "Task 001 – Agreement Rate Session Aggregation and Admin Report Projection"
task_id: "task_001"
story_id: "us_045"
epic: "EP-008"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_045 — AI-Human Agreement Rate Tracking and Admin Reporting
- **Story Location:** .propel/context/tasks/EP-008/us_045/us_045.md
- **Acceptance Criteria:**
  - AC-1: Compute session agreement rate as `(Accepted / total reviewed) x 100`, where Rejected and Substituted count as not accepted.
  - AC-2: Persist session agreement metric with coding-session metadata and expose it for per-session and aggregate views on SCR-023.
  - AC-3: Provide aggregate dashboard projections: overall agreement rate, by-provider/staff rates, action breakdown, and recently rejected codes.
  - AC-4: Expose threshold-breach signal for aggregate rate below 98% so UI can render amber/red with text label.
- **Requirement Tags:** FR-042, AIR-Q01
- **Edge Cases:**
  - Session with zero reviewed suggestions remains `In Progress` and must not finalize agreement rate.
  - Substitute with same code value as AI suggestion remains `Substituted` in Phase 1 metrics (no normalization to `Accepted`).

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

> Backend metric-calculation and reporting-contract task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL + pgvector extension | PostgreSQL 16 |
| Jobs/Telemetry | Hangfire + Serilog | 1.8+ / 3.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | N/A |

> Agreement metrics must be deterministic, idempotent for recalculation, and safe under concurrent review completion.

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
Implement agreement-rate computation finalization and admin-report projection contracts for medical coding sessions. The backend must compute final session agreement only when review is complete, persist the metric with session context, and provide aggregated reporting slices used by SCR-023.

This task owns deterministic metric calculations, per-session persistence links, aggregate query projections, and threshold status signaling for UI severity states.

## Dependent Tasks
- **EP-008/us_044/task_001** — Mandatory — requires accepted/rejected/substituted action persistence.
- **EP-008/us_043/task_001** — Mandatory — requires code suggestion projection contracts and session grouping context.
- **EP-008/us_042/task_002** — Mandatory — requires persisted `MedicalCodeSuggestion` baseline records.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/AgreementRateDashboardResponse.cs | Admin dashboard aggregate/per-provider/recent-rejections response contracts |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/AgreementRateAggregationService.cs | Finalize session metric and compute dashboard aggregates |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/AgreementRateService.cs | Align formula and in-progress guard behavior with us_045 acceptance criteria |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Expose read endpoint for SCR-023 metrics and breakdowns |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Queries/GetAgreementRateDashboardQuery.cs | Add grouped projections by provider/staff and recent rejected code slices |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Map session metric metadata fields and projection indexes |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Log metric finalization/update events for reporting transparency |

## Implementation Plan
1. Implement deterministic finalize rule: compute agreement only when all suggestions are reviewed or session is explicitly closed.
2. Enforce formula semantics where only `Accepted` increments numerator and `Rejected`/`Substituted` remain denominator-only.
3. Persist finalized metric with coding-session metadata for per-session retrieval.
4. Build aggregate projections for global rate, by-provider/staff rates, and accepted/rejected/substituted breakdown counts.
5. Add recent rejected-code projection for model-improvement review table.
6. Emit threshold classification data (`MeetsTarget`, `BelowTargetAmber`, `BelowTargetRed`) using the 98% target.
7. Keep metric recalculation idempotent to prevent duplicate writes during retries.
8. Extend audit logging for metric finalization and recalculation updates.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   ├── design.md
│       │   ├── models.md
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       └── tasks/
│           └── EP-008/
│               ├── us_043/
│               │   ├── task_001_be_code_suggestion_citation_projection_and_review_contracts.md
│               │   └── task_002_fe_scr018_trust_first_citation_layout_and_loading_states.md
│               ├── us_044/
│               │   ├── us_044.md
│               │   ├── task_001_be_code_review_action_workflow_audit_and_agreement_tracking.md
│               │   └── task_002_fe_scr018_review_actions_and_substitute_interaction_states.md
│               └── us_045/
│                   └── us_045.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> us_045 extends existing trust-first review workflow into admin-facing quality reporting.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/AgreementRateDashboardResponse.cs | Add contracts for aggregate and breakdown metric projections |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/AgreementRateAggregationService.cs | Implement session finalization and aggregate metric query logic |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/AgreementRateService.cs | Align formula and zero-reviewed session behavior |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Add endpoint for SCR-023 agreement report data |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Queries/GetAgreementRateDashboardQuery.cs | Add provider/staff and recent-rejected projections |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register metadata mapping and query indexes |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add metric lifecycle audit entries |

## External References
- https://learn.microsoft.com/aspnet/core/web-api/
- https://learn.microsoft.com/ef/core/querying/complex-query-operators
- https://learn.microsoft.com/ef/core/saving/concurrency

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for backend API.
- [ ] Finalized session agreement rate uses `Accepted / reviewed` formula exactly.
- [ ] Session with zero reviewed suggestions is not finalized and remains in-progress.
- [ ] Per-session metric retrieval returns persisted session-linked value.
- [ ] Aggregate endpoint returns overall, by-provider/staff, and action-breakdown data.
- [ ] Recent rejected-code slice returns expected rows for model review.
- [ ] Threshold classification flags correctly when aggregate falls below 98%.
- [ ] Metric finalization/recalculation events are audit logged.

## Implementation Checklist
- [ ] Add agreement dashboard response contracts
- [ ] Implement session finalization gate and formula
- [ ] Persist finalized session agreement metric metadata
- [ ] Add aggregate, provider/staff, and action-breakdown projections
- [ ] Add recent rejected-code projection slice
- [ ] Add 98% threshold classification output
- [ ] Add idempotent recalculation and concurrency safeguards
- [ ] Add and validate agreement metric audit events
