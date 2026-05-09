---
title: "Task 002 – SCR-017 De-Dup Badges and Source Reference Panel"
task_id: "task_002"
story_id: "us_037"
epic: "EP-006"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_037 — Clinical Data De-Duplication with Source Reference Retention
- **Story Location:** .propel/context/tasks/EP-006/us_037/us_037.md
- **Acceptance Criteria:**
  - AC-2: Canonical data points on SCR-017 show expandable source references including all contributing documents.
  - AC-3: Newly merged duplicates continue to map to the same canonical entry without UI chain confusion.
  - AC-4: Below-threshold non-duplicates render as independent entries with no accidental collapse.
- **Requirement Tags:** FR-037, SCR-017, UXR-403
- **Edge Cases:**
  - Records pending dedup due to missing embeddings render with a clear `De-duplication pending` indicator.
  - Long source-document lists remain readable through expandable disclosure instead of overloading the default card layout.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-017-patient-360.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-017 |
| **UXR Requirements** | UXR-403, UXR-302, UXR-205, UXR-501 |
| **Design Tokens** | .propel/context/docs/designsystem.md#44-ai-data-badges-uxr-403, .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#411-alert-banner |

> SCR-017 must retain desktop-first data-density while adding clear canonical/duplicate/source-reference context.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and dedup-specific variants
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + clinical profile state | React 18 |
| Backend Dependency | ASP.NET Core SCR-017 profile APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |
| AI/ML | N/A | — |

> Dedup information should improve clarity without reducing scannability of core vitals, medication, diagnosis, and allergy cards.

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
Implement SCR-017 UI updates so staff can quickly distinguish canonical versus duplicate-derived data points, open an inline source reference panel for each canonical entry, and see dedup-pending indicators where embedding data is unavailable. The view must keep non-duplicate records independent, maintain desktop-first information density, and remain aligned with AI badge standards.

This task consumes dedup/source-reference contracts from task_001 and focuses on staff-facing traceability and confidence cues.

## Dependent Tasks
- **EP-006/us_037/task_001** — Mandatory — canonical dedup rules and source-reference projection contract.
- **EP-006/us_036/task_002** — Mandatory — aggregated profile data feed.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated Staff route and shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Render canonical cards, pending indicators, and source-reference expansion |
| CREATE | app/src/services/patient360DedupApi.ts | Fetch dedup-aware clinical profile payload |
| CREATE | app/src/types/patient360Dedup.ts | Canonical, duplicate-source, and pending-state contracts |
| CREATE | app/src/components/patient360/SourceReferencePanel.tsx | Expandable list of contributing source documents |
| MODIFY | app/src/components/patient360/DataPointCard.tsx | Display canonical badge and dedup status indicators |
| MODIFY | app/src/components/common/AiBadge.tsx | Add visual variant for dedup-pending data points |
| MODIFY | app/src/context/Patient360Context.tsx | Store source-reference expansion state and dedup metadata |
| MODIFY | app/src/routes/AppRoutes.tsx | Ensure SCR-017 route consumes dedup-aware payload |

## Implementation Plan
1. Extend SCR-017 data contracts to include canonical flags, merged links, and source-document reference lists.
2. Render canonical entries as primary cards while retaining distinct non-duplicates as separate cards.
3. Add per-card source-reference expansion panel listing all contributing documents for canonical entries.
4. Add clear dedup-pending badge when backend reports missing-embedding records not yet deduplicated.
5. Prevent UI chain confusion by always showing duplicates as contributors to canonical entries, not nested duplicate cards.
6. Preserve current tab segmentation (Vitals, Medications, Diagnoses, Allergies) while applying dedup metadata consistently.
7. Keep desktop-first layout density and responsive fallback behavior aligned with SCR-017 wireframe expectations.
8. Ensure loading behavior and badge semantics remain compliant with UXR-501 and UXR-403.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-006/
│       │       └── us_037/
│       │           ├── task_001_be_dedup_chain_enforcement_and_source_reference_projection.md
│       │           └── us_037.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-017-patient-360.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-017 exists and this story extends card metadata and source reference interactions.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Add dedup-aware card rendering and expansion behavior |
| CREATE | app/src/services/patient360DedupApi.ts | Add API integration for dedup/source-reference payload |
| CREATE | app/src/types/patient360Dedup.ts | Define dedup-aware profile contracts |
| CREATE | app/src/components/patient360/SourceReferencePanel.tsx | Add source-document reference panel |
| MODIFY | app/src/components/patient360/DataPointCard.tsx | Display canonical and dedup state cues |
| MODIFY | app/src/components/common/AiBadge.tsx | Add dedup-pending visual variant |
| MODIFY | app/src/context/Patient360Context.tsx | Store dedup and source-panel state |
| MODIFY | app/src/routes/AppRoutes.tsx | Route SCR-017 through dedup-aware data path |

## External References
- https://react.dev/learn/managing-state
- https://www.w3.org/WAI/WCAG22/quickref/
- https://developer.mozilla.org/docs/Web/Accessibility/ARIA

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA
- [x] SCR-017 canonical entries render with clear dedup badge treatment
- [x] Source-reference expansion shows all contributing documents for canonical entries
- [x] Non-duplicate records remain independently visible and are not collapsed
- [x] Dedup-pending records show `De-duplication pending` indicator
- [x] Duplicate chain presentation remains one-level and non-nested in UI
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add dedup-aware SCR-017 API contract and types
- [x] Render canonical cards with source-reference expansion
- [x] Keep non-duplicate records independent in each tab
- [x] Add dedup-pending indicator styling and copy
- [x] Prevent nested duplicate chain rendering
- [x] Preserve desktop-first layout and responsive behavior
- [x] Validate accessibility for disclosure and badges
- [ ] Validate wireframe alignment and state coverage
