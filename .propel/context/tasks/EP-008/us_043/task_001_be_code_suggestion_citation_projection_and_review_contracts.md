---
title: "Task 001 – Code Suggestion Citation Projection and Review Contracts"
task_id: "task_001"
story_id: "us_043"
epic: "EP-008"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_043 — Trust-First Code Review Panel with Source Citations
- **Story Location:** .propel/context/tasks/EP-008/us_043/us_043.md
- **Acceptance Criteria:**
  - AC-1: API payload supports citation-first rendering by returning source reference and snippet fields required before action controls are shown.
  - AC-2: Contract preserves enforced content order by providing a dedicated citation block and action-state block.
  - AC-3: Pending suggestions expose code, description, confidence metadata, source citation, and snippet for SCR-018 projection.
  - AC-4: API supports loading-state UX by returning deterministic pending/processing signals used by skeleton rendering.
- **Requirement Tags:** FR-041, UC-012, AIR-S02, UXR-103
- **Edge Cases:**
  - If source document is deleted, return `Source document no longer available` while keeping stored snippet reviewable.
  - If extracted snippet exceeds 500 chars, return truncated preview plus expansion metadata for full snippet retrieval.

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

> Backend projection and review-action contract task only. UI layout enforcement is implemented in task_002.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Logging | Serilog | 3.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | N/A |

> Contract changes must remain backward-compatible with existing code-suggestion workflow from us_042.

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
Implement backend read/projection contracts for SCR-018 so each pending medical code suggestion is returned with trust-first evidence fields required before review actions are exposed. The service must provide deterministic citation and snippet metadata, source-unavailable fallback text, snippet truncation metadata, and processing-state flags consumed by frontend loading/skeleton behavior.

This task owns API contract shaping, projection ordering semantics, missing-source fallback, and review-action safety guards.

## Dependent Tasks
- **EP-008/us_042/task_002** — Mandatory — requires persisted `MedicalCodeSuggestion` records with `StaffAction = Pending`.
- **EP-DATA-I/us_009/task_002** — Mandatory — requires `MedicalCodeSuggestion` source and snippet fields.
- **EP-007/us_041/task_001** — Recommended — reuse redacted telemetry patterns for payload validation/fallback logging.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/CodeSuggestionReviewCardDto.cs | Trust-first response contract with citation block and snippet metadata |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/CodeSuggestionCitationProjectionService.cs | Builds source reference fallback and snippet truncation metadata |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Add/extend SCR-018 query endpoint and optional full-snippet endpoint |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/CodeSuggestionQueryService.cs | Return pending suggestions with citation-first fields and ordering contract |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Resolve source filename/page projection and deleted-document fallback text |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Add query mapping/index tuning for pending suggestions + citation fields |

## Implementation Plan
1. Define SCR-018 response DTO with explicit `Citation`, `SnippetPreview`, `SnippetHasMore`, `Confidence`, and `ReviewActionState` sections.
2. Project pending suggestions so citation/snippet data is always populated before action metadata in the response contract.
3. Implement deleted-source fallback: if source document missing, return `Source document no longer available` without dropping suggestion.
4. Implement snippet truncation to 500 chars with expansion metadata and full-snippet retrieval contract.
5. Add processing-state signal (`SuggestionsLoading`/`ProcessingInProgress`) for frontend skeleton handling.
6. Keep accept/reject/substitute endpoints unchanged but validate that pending-card payload includes required trust-first evidence fields.
7. Emit structured logs for fallback/truncation events and missing citation anomalies.
8. Validate response determinism for same patient/session to prevent UI flicker and ordering drift.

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
│           └── EP-008/
│               ├── us_042/
│               │   ├── task_001_ai_clinical_bert_icd10_cpt_inference_and_schema_guardrails.md
│               │   ├── task_002_be_medical_code_suggestion_persistence_and_low_confidence_projection.md
│               │   └── task_003_db_medical_code_suggestion_idempotency_indexes_and_pipeline_slo_metrics.md
│               └── us_043/
│                   └── us_043.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Task scope is limited to backend projection contracts and trust-first evidence availability; frontend layout enforcement is handled separately.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Contracts/CodeSuggestionReviewCardDto.cs | Add citation-first SCR-018 response model |
| CREATE | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/CodeSuggestionCitationProjectionService.cs | Add citation fallback and snippet truncation mapper |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Controllers/ClinicalCodeSuggestionController.cs | Expose trust-first list/query contracts for SCR-018 |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalIntelligence/Services/CodeSuggestionQueryService.cs | Return pending suggestions with required citation/snippet ordering metadata |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Resolve document reference text and deleted-source fallback |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Tune query mapping/indexes for pending-code retrieval |

## External References
- https://learn.microsoft.com/aspnet/core/web-api/
- https://learn.microsoft.com/ef/core/querying/
- https://owasp.org/www-project-top-ten/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for backend API.
- [ ] SCR-018 query response includes citation and snippet fields for every pending suggestion.
- [ ] Deleted-source case returns `Source document no longer available` and keeps suggestion reviewable.
- [ ] Snippets longer than 500 chars return truncated preview with expansion metadata.
- [ ] Processing-in-progress signal is available for frontend skeleton state.
- [ ] Review-action endpoints continue to work with new projection contract.
- [ ] Structured logs capture citation fallback/truncation cases without PHI leakage.

## Implementation Checklist
- [ ] Add trust-first review-card DTO contract
- [ ] Add citation projection service with deleted-source fallback
- [ ] Add snippet truncation and expand contract metadata
- [ ] Update SCR-018 query controller/service projection
- [ ] Add processing-in-progress response signal
- [ ] Preserve accept/reject/substitute endpoint compatibility
- [ ] Validate deterministic ordering and payload completeness
- [ ] Add fallback telemetry for operations
