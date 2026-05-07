---
title: "Task 001 – Accessibility Foundations, Focus Semantics, and Shared Wrappers"
task_id: "task_001"
story_id: "us_053"
epic: "EP-011"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_053 — WCAG 2.2 AA Compliance Across All Screens
- **Story Location:** .propel/context/tasks/EP-011/us_053/us_053.md
- **Acceptance Criteria:**
  - AC-2: Every focusable element shows visible focus indication with at least 3:1 contrast.
  - AC-3: Risk, AI confidence, and appointment status never rely on color alone.
  - AC-4: Labels, alt text, decorative icon handling, and modal focus traps meet screen-reader expectations.
- **Requirement Tags:** UXR-201, UXR-203, UXR-205
- **Edge Cases:**
  - Third-party UI primitives that are not accessible out of the box must be wrapped or replaced.
  - Any design-token pair failing minimum contrast must be corrected centrally instead of patched ad hoc per screen.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/ (SCR-001 through SCR-023) |
| **Screen Spec** | .propel/context/docs/figma_spec.md, .propel/context/docs/designsystem.md |
| **UXR Requirements** | UXR-201, UXR-203, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md#3-design-tokens, .propel/context/docs/designsystem.md#43-risk-badge |

> Use all 23 wireframes as the visual baseline and fix shared patterns centrally before screen-level cleanup.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Styling | Existing SPA styling system / CSS modules or equivalent | Current repo baseline |
| Routing | React Router | 6.x |
| Accessibility Testing | axe / WAVE / screen reader verification | Current repo baseline |
| Design System | Internal design token system | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Shared accessibility primitives should eliminate repeated per-screen fixes wherever possible.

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
Establish shared frontend accessibility foundations that all screens inherit: consistent focus treatment, semantic labeling helpers, accessible modal behavior, and non-color-only status patterns. This task reduces accessibility debt at the component-system layer before screen-specific remediation.

This task owns reusable a11y wrappers, design-token/focus updates, and shared status badge semantics for risk, confidence, and appointment state indicators.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — React SPA project structure baseline.
- **EP-010/us_051/task_002** — Recommended — frontend rendering hardening may share common component touchpoints.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/components/common/**/*.tsx | Add shared labeling, `aria-*`, and decorative icon semantics |
| MODIFY | app/src/components/common/Modal*.tsx | Enforce focus trap, initial focus, and restore-focus behavior |
| MODIFY | app/src/styles/tokens.* | Update focus ring and contrast-compliant token usage |
| MODIFY | app/src/components/common/Badge*.tsx | Add icon + text semantics for risk/confidence/status indicators |
| CREATE | app/src/components/accessibility/AccessibleField.tsx | Wrap labels, descriptions, and error messaging consistently |
| CREATE | app/src/components/accessibility/FocusScope.tsx | Reusable focus-trap utility for dialogs and overlays |

## Implementation Plan
1. Update shared focus styles to meet 3:1 contrast and visible state requirements.
2. Add accessible field wrapper patterns for labels, help text, and errors.
3. Enforce decorative icon hiding and meaningful icon labeling rules.
4. Harden modal/dialog primitives with focus trap and focus restoration behavior.
5. Replace color-only badge/status patterns with text + icon semantics.
6. Audit and wrap third-party components that fail WCAG defaults.
7. Document shared accessibility primitives for downstream screen remediation.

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
│       │       └── us_053/
│       │           └── us_053.md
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

> us_053 starts with shared a11y primitives so screen-level fixes stay consistent across all 23 screens.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/components/common/**/*.tsx | Add consistent semantics, labels, and decorative icon handling |
| MODIFY | app/src/components/common/Modal*.tsx | Enforce focus trap and keyboard dialog behavior |
| MODIFY | app/src/styles/tokens.* | Add contrast-compliant focus treatment and token corrections |
| MODIFY | app/src/components/common/Badge*.tsx | Add text + icon status semantics for non-color-only communication |
| CREATE | app/src/components/accessibility/AccessibleField.tsx | Standardize field labeling and assistive text patterns |
| CREATE | app/src/components/accessibility/FocusScope.tsx | Provide reusable focus management for overlays/dialogs |

## External References
- https://www.w3.org/WAI/WCAG22/quickref/
- https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/
- https://dequeuniversity.com/rules/axe/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [ ] Shared focus styles visibly meet 3:1 contrast requirement.
- [ ] Form controls use associated labels or equivalent `aria-*` labeling.
- [ ] Decorative icons are hidden from assistive tech and meaningful icons are labeled.
- [ ] Modal dialogs trap focus and restore focus on close.
- [ ] Risk/confidence/status badges communicate with color + text/icon.
- [ ] Visual comparison completed against representative wireframes at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Update shared focus ring and contrast token usage
- [ ] Add reusable accessible field wrapper
- [ ] Add reusable modal focus-scope utility
- [ ] Fix decorative and semantic icon accessibility behavior
- [ ] Replace color-only badge/status communication patterns
- [ ] Wrap or replace inaccessible third-party primitives
- [ ] Document shared accessibility implementation rules
- [ ] Validate representative screens against shared component updates
