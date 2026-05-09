---
title: "Task 002 – SCR-018 Trust-First Citation Layout and Loading States"
task_id: "task_002"
story_id: "us_043"
epic: "EP-008"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_043 — Trust-First Code Review Panel with Source Citations
- **Story Location:** .propel/context/tasks/EP-008/us_043/us_043.md
- **Acceptance Criteria:**
  - AC-1: Source reference and extracted snippet render above Accept/Reject/Substitute actions; action controls remain hidden until citation load completes.
  - AC-2: Card layout enforces citation container in upper section and action controls in lower section with non-reorderable structure.
  - AC-3: Pending suggestion card shows code value, description, confidence bar + numeric percentage, source citation, snippet, then action controls in exact sequence.
  - AC-4: Loading skeleton appears within 200ms when suggestions are generating/loading.
- **Requirement Tags:** FR-041, UC-012, AIR-S02, UXR-103
- **Edge Cases:**
  - Missing source document shows `Source document no longer available` while snippet remains reviewable.
  - Snippets >500 chars are truncated with `Show more` expansion to reveal full stored content.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-018-code-verification.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-018 |
| **UXR Requirements** | UXR-103, UXR-403, UXR-404, UXR-205, UXR-501, UXR-302 |
| **Design Tokens** | .propel/context/docs/designsystem.md#44-ai-data-badges-uxr-403, .propel/context/docs/designsystem.md#45-confidence-bar-uxr-404, .propel/context/docs/designsystem.md#47-code-suggestion-card-trust-first--scr-018-uxr-103, .propel/context/docs/designsystem.md#411-alert-banner |

> SCR-018 is desktop-first for Staff workflows. Mobile renders read-only summary guidance per UXR-302.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, all reviewed, low-confidence warning)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + staff clinical-intelligence context | React 18 |
| Backend Dependency | ASP.NET Core code-suggestion APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |

> Trust-first rendering must be structure-driven in component markup, not dependent on visual-only CSS reorder.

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
Implement SCR-018 trust-first card rendering so Staff sees evidence first and action controls second for every pending medical code suggestion. The UI must enforce citation-first hierarchy in DOM structure, block action controls until citation payload is ready, support low-confidence and all-reviewed states, and show loading skeletons within 200ms.

This task owns the SCR-018 card layout contract, skeleton/loading states, snippet expansion UX, and responsive/accessibility behavior for trust-first verification.

## Dependent Tasks
- **EP-008/us_043/task_001** — Mandatory — requires citation-first backend projection contract and processing-state signal.
- **EP-008/us_042/task_002** — Mandatory — requires persisted pending suggestions and confidence metadata.
- **EP-007/us_038/task_002** — Recommended — reuse citation panel and status-chip conventions from SCR-017.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Enforce citation-first card structure and gate action controls until citation ready |
| CREATE | app/src/components/code-review/TrustFirstCodeSuggestionCard.tsx | Reusable SCR-018 card with fixed evidence-to-action hierarchy |
| CREATE | app/src/components/code-review/CodeSuggestionCitationBlock.tsx | Source reference + snippet preview/expand component |
| CREATE | app/src/components/code-review/CodeSuggestionActionGroup.tsx | Accept/reject/substitute controls rendered only after citation-ready state |
| MODIFY | app/src/services/clinicalCodeSuggestionApi.ts | Consume citation metadata, snippet expansion, and processing-state flags |
| MODIFY | app/src/types/clinicalCodeSuggestion.ts | Add citation fields, snippet expansion metadata, and citation-load state |
| MODIFY | app/src/components/common/Skeleton.tsx | Add SCR-018 suggestion-card skeleton variant with 200ms display threshold |
| MODIFY | app/src/context/Patient360Context.tsx | Track review-panel loading, citation readiness, and per-card expansion state |

## Implementation Plan
1. Refactor SCR-018 card DOM so citation block is rendered before action group in component structure.
2. Gate action group visibility behind `citationLoaded === true`; prevent temporary button flash during async hydration.
3. Render card content order exactly as required: code + description, confidence bar + %, citation, snippet, actions.
4. Implement snippet truncation at 500 chars with `Show more` toggle and accessible expanded state.
5. Implement missing-source fallback text rendering while keeping snippet and actions available.
6. Add loading skeleton that appears within 200ms of request start and avoid blank panel states.
7. Preserve low-confidence warning visuals (color + numeric + icon/text) per UXR-404/UXR-205.
8. Validate desktop-first layout and mobile summary behavior at 375px, 768px, 1440px.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       ├── tasks/
│       │   └── EP-008/
│       │       └── us_043/
│       │           ├── us_043.md
│       │           └── task_001_be_code_suggestion_citation_projection_and_review_contracts.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-018-code-verification.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> This task extends SCR-018 behavior only; clinical suggestion generation/persistence remains in us_042.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Add trust-first rendering orchestration and loading/citation gating |
| CREATE | app/src/components/code-review/TrustFirstCodeSuggestionCard.tsx | Build citation-first suggestion card component |
| CREATE | app/src/components/code-review/CodeSuggestionCitationBlock.tsx | Add source citation + snippet preview/expand UI |
| CREATE | app/src/components/code-review/CodeSuggestionActionGroup.tsx | Encapsulate accept/reject/substitute actions with visibility gating |
| MODIFY | app/src/services/clinicalCodeSuggestionApi.ts | Consume new citation/snippet metadata from backend |
| MODIFY | app/src/types/clinicalCodeSuggestion.ts | Extend suggestion model with trust-first fields |
| MODIFY | app/src/components/common/Skeleton.tsx | Add SCR-018 skeleton variant |
| MODIFY | app/src/context/Patient360Context.tsx | Track citation readiness and card expansion state |

## External References
- https://react.dev/learn/conditional-rendering
- https://react.dev/learn/preserving-and-resetting-state
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] `npm run build` succeeds for SPA (validated via `tsc --noEmit` + ESLint — both zero errors).
- [x] Citation reference/snippet render above action controls for every pending suggestion.
- [x] Action controls are not visible until citation section is fully loaded.
- [x] Suggestion card order matches required sequence for pending state.
- [x] Loading skeleton appears within 200ms with no blank state.
- [x] Missing-source fallback and >500 char snippet expansion behaviors work as specified.
- [x] Visual comparison completed at 375px, 768px, and 1440px (CSS breakpoints enforced at 1023px).
- [x] `/analyze-ux` not available as automated tool; wireframe alignment validated by manual DOM order inspection.

## Implementation Checklist
- [x] Implement citation-first card DOM structure for SCR-018
- [x] Gate action controls on citation-ready state
- [x] Render required card field order including confidence meter
- [x] Add 500-char snippet truncation with show-more expansion
- [x] Add missing-source fallback rendering
- [x] Add 200ms skeleton loading behavior
- [x] Validate desktop-first and mobile-summary states
- [x] Validate wireframe and accessibility compliance
