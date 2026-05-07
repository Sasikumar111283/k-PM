---
title: "Task 001 – Responsive Grid, Touch Targets, and Overflow Foundations"
task_id: "task_001"
story_id: "us_054"
epic: "EP-011"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_054 — Responsive Layout at Three Breakpoints
- **Story Location:** .propel/context/tasks/EP-011/us_054/us_054.md
- **Acceptance Criteria:**
  - AC-1: All 23 screens render at 320px, 768px, and 1024px without horizontal scrolling.
  - AC-3: All interactive controls meet minimum 44x44px touch target size.
- **Requirement Tags:** UXR-301, UXR-303
- **Edge Cases:**
  - Tables with too many columns convert to responsive cards at 320px instead of forcing horizontal overflow.
  - Tall modals remain usable on small devices with `max-height: 90vh` and internal scrolling.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/ (SCR-001 through SCR-023) |
| **Screen Spec** | .propel/context/docs/figma_spec.md |
| **UXR Requirements** | UXR-301, UXR-303 |
| **Design Tokens** | .propel/context/docs/designsystem.md#3-design-tokens, .propel/context/docs/designsystem.md#410-modal |

> Use the 320px, 768px, and 1024px responsive wireframes as the baseline for shared layout behavior.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Styling | Existing SPA styling system / CSS modules or equivalent | Current repo baseline |
| Routing | React Router | 6.x |
| Design System | Internal responsive grid and spacing tokens | Current repo baseline |
| UI Testing | Browser responsive validation + Playwright/UX review | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Shared responsive primitives should prevent screen-specific overflow bugs from recurring.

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
Establish shared responsive layout foundations so all screens honor the three required breakpoints and avoid horizontal overflow. This task centralizes grid, spacing, modal, table, and touch-target behavior before screen-specific responsive fixes are applied.

This task owns breakpoint tokens, container/grid rules, tap-target sizing, mobile modal behavior, and reusable responsive table-to-card patterns.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — React SPA project structure and CSS baseline.
- **EP-011/us_053/task_001** — Recommended — shared primitives may overlap with accessibility-focused component updates.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/styles/tokens.* | Add or align 320px, 768px, and 1024px breakpoint tokens |
| MODIFY | app/src/styles/layout.* | Enforce responsive grid columns, gutters, and margins |
| MODIFY | app/src/components/common/**/*.tsx | Ensure shared controls meet 44x44px touch target minimum |
| MODIFY | app/src/components/common/Modal*.tsx | Add `max-height: 90vh` and internal scroll behavior on mobile |
| CREATE | app/src/components/responsive/ResponsiveTableCard.tsx | Provide table-to-card fallback for narrow screens |
| MODIFY | app/src/components/common/Table*.tsx | Switch to responsive card mode where column count exceeds mobile fit |

## Implementation Plan
1. Normalize breakpoint tokens and shared container/grid rules for 320px, 768px, and 1024px.
2. Remove shared overflow sources such as fixed-width containers and non-wrapping layouts.
3. Enforce 44x44px minimum touch-target sizing on shared buttons, links, inputs, and icon controls.
4. Add mobile-safe modal sizing with internal scroll for tall dialog content.
5. Implement reusable table-to-card transformation for dense data views on 320px.
6. Validate shared layout primitives against representative patient, staff, and admin screens.
7. Document responsive guardrails for downstream screen-level implementation.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   └── EP-011/
│       │       └── us_054/
│       │           └── us_054.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-001-registration.html
│               ├── ...
│               └── wireframe-SCR-023-ai-report.html
├── app/
│   └── src/
│       ├── components/
│       └── styles/
└── README.md
```

> us_054 starts with shared responsive rules so individual screens inherit correct baseline behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/styles/tokens.* | Add or align breakpoint and spacing tokens for required viewport widths |
| MODIFY | app/src/styles/layout.* | Enforce responsive columns, gutters, margins, and overflow constraints |
| MODIFY | app/src/components/common/**/*.tsx | Ensure shared controls satisfy touch-target minimums |
| MODIFY | app/src/components/common/Modal*.tsx | Add mobile-safe modal height and scroll handling |
| CREATE | app/src/components/responsive/ResponsiveTableCard.tsx | Add reusable mobile card fallback for dense tabular content |
| MODIFY | app/src/components/common/Table*.tsx | Route oversized tables through responsive card presentation |

## External References
- https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html
- https://developer.mozilla.org/en-US/docs/Web/CSS/CSS_grid_layout
- https://web.dev/responsive-web-design-basics/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [ ] Representative screens show no horizontal scroll at 320px, 768px, and 1024px.
- [ ] Shared interactive controls meet 44x44px tap target minimum.
- [ ] Dense tables render as cards on 320px where needed.
- [ ] Tall modals remain fully usable with internal scroll on mobile.
- [ ] Visual comparison completed against representative wireframes at 320px, 768px, and 1024px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Align shared breakpoint tokens and grid primitives
- [ ] Remove shared overflow-causing layout patterns
- [ ] Enforce 44x44px touch targets on shared controls
- [ ] Add mobile-safe modal sizing and scroll behavior
- [ ] Implement responsive table-to-card fallback component
- [ ] Apply card fallback to shared table primitives
- [ ] Document responsive implementation guardrails
- [ ] Validate representative screens across required breakpoints
