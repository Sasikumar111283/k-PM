---
title: "Task 001 – Patient 360 Tabbed Projection, Source Snippets, and Processing Indicator"
task_id: "task_001"
story_id: "us_038"
epic: "EP-007"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_038 — 360° Patient View Tabbed Display
- **Story Location:** .propel/context/tasks/EP-007/us_038/us_038.md
- **Acceptance Criteria:**
  - AC-1: SCR-017 data API returns non-duplicate `PatientClinicalDataPoint` items grouped by `Category` for Vitals, Medications, Diagnoses, and Allergies tabs.
  - AC-2: Unreviewed AI-origin items expose status metadata needed to render blue `AI` chip.
  - AC-3: Staff-confirmed items expose status metadata needed to render green `✓` chip.
  - AC-4: Pending-review items expose status metadata needed to render grey clock chip with text label.
  - AC-5: Each item returns source document reference plus original extracted text snippet for expandable citation view.
  - AC-6: All inference and enrichment calls used by this flow remain on localhost/internal endpoints only.
- **Requirement Tags:** UC-011, AIR-S01, UXR-403
- **Edge Cases:**
  - If no processed documents exist, API returns deterministic empty-state payload per category.
  - If one or more documents are still in `Processing`, API returns currently available data plus `processingInProgress` indicator for top-banner display.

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

> Backend SCR-017 data contract task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL + pgvector | PostgreSQL 16 |
| Background Jobs | Hangfire (status source) | 1.8+ |
| Security | Internal-only AI endpoint policy | AIR-S01 |
| Observability | Serilog + API metrics | 3.x |
| Mobile | N/A | N/A |

> Returned records must exclude duplicate rows (`IsDuplicate = true`) from tab payloads while retaining citation fields for canonical entries.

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
Implement backend SCR-017 projection endpoints so staff can retrieve a complete category-tabbed 360-degree clinical profile with review-status metadata, source document references, and extracted text snippets for every displayed data point. The API must expose deterministic empty and processing-in-progress states, filter out duplicate-linked rows from primary tab rendering, and preserve AIR-S01 constraints by keeping all inference-related calls internal.

This task owns tabbed projection DTOs, citation detail contracts, processing-status signal propagation, and PHI-safe internal endpoint boundaries.

## Dependent Tasks
- **EP-006/us_037/task_001** — Mandatory — canonical dedup chain and source-reference projection rules.
- **EP-006/us_036/task_002** — Mandatory — aggregated patient clinical data feed.
- **EP-DATA-I/us_009** — Mandatory — `PatientClinicalDataPoint` schema.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Controllers/Patient360Controller.cs | SCR-017 tabbed data and citation endpoints |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/Patient360ProjectionService.cs | Category grouping, duplicate filtering, and status projection |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/Patient360TabbedDto.cs | Tabbed category response contracts |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/Patient360CitationDto.cs | Source reference and extracted snippet contract |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Expose processing-in-progress signal for active documents |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Include review-status metadata projection |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/InternalEndpointPolicy.cs | Ensure AI/data enrichment endpoints remain internal-only |
| MODIFY | src/PropelIQ.Api/Program.cs | Register SCR-017 projection services and routes |

## Implementation Plan
1. Add SCR-017 read endpoint returning four explicit category buckets (Vitals, Medications, Diagnoses, Allergies).
2. Filter out duplicate rows from top-level tab results while preserving canonical citation metadata.
3. Add item-level status projection (`AiUnreviewed`, `Confirmed`, `Unreviewed`) for chip rendering without frontend inference logic.
4. Include source document metadata and extracted text snippet in expandable citation payload per item.
5. Return explicit empty-state structure when no processed data points exist.
6. Return processing banner signal when related documents are still in `Queued`/`Processing`.
7. Enforce internal-network-only endpoint policy for any AI-adjacent calls used by this flow.
8. Keep payload deterministic and cache-friendly for subsequent SCR-017 refreshes.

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
│               └── us_038/
│                   └── us_038.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-017 presentation uses this API contract directly rather than recalculating dedup or review status in the browser.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Controllers/Patient360Controller.cs | Add tabbed 360-view read endpoints |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Services/Patient360ProjectionService.cs | Build tabbed payload, citations, and status metadata |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/Patient360TabbedDto.cs | Define category-tabbed response model |
| CREATE | src/PropelIQ.Api/Modules/ClinicalData/Models/Patient360CitationDto.cs | Define source citation detail model |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Provide processing indicator for active documents |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalData/Services/PatientClinicalDataPointService.cs | Surface review status metadata |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/InternalEndpointPolicy.cs | Enforce localhost/internal-only AI call policy |
| MODIFY | src/PropelIQ.Api/Program.cs | Register projection services and routes |

## External References
- https://learn.microsoft.com/aspnet/core/web-api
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
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] SCR-017 API returns four category tabs with only non-duplicate data points
- [ ] Item status metadata supports AI, confirmed, and unreviewed chip rendering
- [ ] Source citation payload includes document reference and extracted text snippet
- [ ] Empty-state payload is returned when no processed documents exist
- [ ] Processing-in-progress indicator is returned when relevant documents are still processing
- [ ] No external model API endpoints are invoked by this flow (internal-only policy)

## Implementation Checklist
- [ ] Add SCR-017 tabbed projection endpoint
- [ ] Group payload by category with duplicate filtering
- [ ] Add review-status metadata projection
- [ ] Add per-item source citation detail payload
- [ ] Add empty-state and processing-in-progress response flags
- [ ] Enforce internal-only AI endpoint policy for this flow
- [ ] Validate deterministic response behavior and status signals
- [ ] Build and verify end-to-end SCR-017 API contract
