---
title: "Task 002 – SCR-017 Tabbed View, Status Chips, and Citation Expansion"
task_id: "task_002"
story_id: "us_038"
epic: "EP-007"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_038 — 360° Patient View Tabbed Display
- **Story Location:** .propel/context/tasks/EP-007/us_038/us_038.md
- **Acceptance Criteria:**
  - AC-1: SCR-017 renders four tabs (Vitals, Medications, Diagnoses, Allergies) with all non-duplicate category items.
  - AC-2: AI-unconfirmed items render blue `AI` chip.
  - AC-3: Staff-confirmed items render green `✓` chip.
  - AC-4: Unreviewed items render grey clock chip with readable text label.
  - AC-5: Clicking a data point expands source document reference and original extracted text snippet.
  - AC-6: No external-model network traffic is emitted from the 360-view UI flow.
- **Requirement Tags:** UC-011, UXR-403, UXR-302, UXR-501, AIR-S01
- **Edge Cases:**
  - Empty categories show guided message: `No clinical data extracted yet — upload PDF documents to populate this view`.
  - While processing is in progress, top banner is shown and currently available data remains visible with auto-refresh behavior.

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
| **Design Tokens** | .propel/context/docs/designsystem.md#44-ai-data-badges-uxr-403, .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#411-alert-banner |

> SCR-017 is desktop-first; mobile should render read-only summary guidance while preserving source-citation access patterns where feasible.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and required status/citation variants
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + patient profile context | React 18 |
| Backend Dependency | ASP.NET Core SCR-017 projection APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |
| AI/ML | N/A | — |

> Chip semantics must not rely on color alone; each state needs explicit icon/text support per UXR-205 and UXR-403.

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
Implement SCR-017 tabbed display behavior so staff can review de-duplicated clinical data by category, quickly identify review state via status chips, and inspect source-cited extracted text per data point. The page must support loading skeletons, empty categories, processing-in-progress banner behavior, and safe internal-only data calls for PHI handling.

This task consumes backend projection contracts from task_001 and focuses on staff-facing review efficiency and traceability.

## Dependent Tasks
- **EP-007/us_038/task_001** — Mandatory — tabbed projection, status metadata, and citation API contract.
- **EP-006/us_037/task_002** — Recommended — prior SCR-017 source-reference panel patterns.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated Staff shell and routing.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Render four-tab layout, processing banner, and empty-category states |
| CREATE | app/src/services/patient360TabbedApi.ts | Retrieve tabbed data and citation payloads |
| CREATE | app/src/types/patient360Tabbed.ts | Define category-tab and citation DTOs |
| MODIFY | app/src/components/patient360/DataPointCard.tsx | Add chip variants for AI, confirmed, and unreviewed states |
| CREATE | app/src/components/patient360/DataPointCitationPanel.tsx | Expandable source reference and snippet section |
| MODIFY | app/src/components/common/AiBadge.tsx | Align chip visuals with UXR-403 token definitions |
| MODIFY | app/src/context/Patient360Context.tsx | Store tab state, expansion state, and refresh timing |
| MODIFY | app/src/routes/AppRoutes.tsx | Ensure SCR-017 route uses tabbed contract workflow |

## Implementation Plan
1. Add API integration for tabbed non-duplicate data and citation metadata.
2. Implement SCR-017 tabs with deterministic category ordering and independent empty states.
3. Apply chip rendering rules for AI, confirmed, and unreviewed states with explicit icon/text labels.
4. Add click-to-expand citation section for source document reference and extracted snippet.
5. Add processing-in-progress top banner while keeping existing data visible.
6. Add loading skeleton within 200 ms of data fetch initiation.
7. Support desktop-first layout and mobile read-only summary fallback behavior.
8. Ensure network requests remain limited to first-party/internal endpoints only.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-007/
│       │       └── us_038/
│       │           ├── task_001_be_patient360_tabbed_projection_source_snippets_and_processing_indicator.md
│       │           └── us_038.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-017-patient-360.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-017 route and baseline page exist; this story adds tabbed projection fidelity and status/citation UX.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Add tabbed display and processing/empty states |
| CREATE | app/src/services/patient360TabbedApi.ts | Add SCR-017 tabbed API client |
| CREATE | app/src/types/patient360Tabbed.ts | Define tabbed view and citation contracts |
| MODIFY | app/src/components/patient360/DataPointCard.tsx | Render review-state chips |
| CREATE | app/src/components/patient360/DataPointCitationPanel.tsx | Add expandable citation details |
| MODIFY | app/src/components/common/AiBadge.tsx | Align AI chip visual semantics |
| MODIFY | app/src/context/Patient360Context.tsx | Store tab and expansion UI state |
| MODIFY | app/src/routes/AppRoutes.tsx | Wire SCR-017 to tabbed data flow |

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
- [x] SCR-017 displays Vitals, Medications, Diagnoses, and Allergies tabs with non-duplicate items
- [x] Blue `AI`, green `✓`, and grey clock chips render with non-color textual/icon cues
- [x] Clicking a data point expands source document reference and extracted snippet
- [x] Empty categories render the required guidance message
- [x] Processing-in-progress indicator shows while preserving currently available data
- [x] Loading skeleton appears within 200 ms of fetch initiation
- [x] Network traffic for this flow remains first-party/internal only
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add tabbed SCR-017 API client and DTOs
- [x] Render four-category tabbed view with stable ordering
- [x] Implement review-status chip variants with accessible labeling
- [x] Add expandable source-citation panel per data point
- [x] Add processing banner and category empty states
- [x] Add loading skeleton timing behavior
- [ ] Validate responsive behavior and wireframe alignment
- [x] Validate internal-only network request behavior for PHI safety
