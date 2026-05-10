---
title: "Task 002 – All-Screen Accessibility Remediation and Keyboard Traversal"
task_id: "task_002"
story_id: "us_053"
epic: "EP-011"
layer: "Frontend"
status: "In Progress (50% Complete)"
estimated_effort_hours: 8
estimated_effort_hours: 16
created: "2026-05-07"
last_updated: "2026-05-10"

# Task - task_002

## Requirement Reference
- **User Story:** us_053 — WCAG 2.2 AA Compliance Across All Screens
- **Story Location:** .propel/context/tasks/EP-011/us_053/us_053.md
- **Acceptance Criteria:**
  - AC-1: All 23 screens report zero WCAG 2.2 AA critical violations in axe/WAVE scans before merge.
  - AC-2: Keyboard Tab traversal reaches every interactive control with visible focus.
  - AC-4: Screen-reader announcements are correct across forms, images/icons, and modals.
- **Requirement Tags:** UXR-201, UXR-203, UXR-205
- **Edge Cases:**
  - Screen-specific custom widgets may need bespoke keyboard ordering or ARIA adjustments.
  - Accessibility regressions on one screen must not be masked by broad pass/fail reporting across the whole app.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/ (all 23 wireframes) |
| **Screen Spec** | .propel/context/docs/figma_spec.md |
| **UXR Requirements** | UXR-201, UXR-203, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md |

> Validate each screen against its wireframe and screen intent, not only against shared components.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router | 6.x |
| Accessibility Testing | axe / WAVE / keyboard / screen reader checks | Current repo baseline |
| Design System | Internal design tokens | Current repo baseline |
| Backend API | ASP.NET Core | .NET 8 LTS |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Screen-level remediation should consume shared accessibility primitives from task_001 wherever possible.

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
Apply accessibility remediation across all 23 application screens so every route satisfies automated scan baselines and manual keyboard/screen-reader expectations. This task performs screen-by-screen cleanup after shared component fixes are in place.

This task owns route-level landmarks, tab order corrections, per-screen labels/alt text, and verification of non-color-only state communication on the affected screens.

## Dependent Tasks
- **EP-011/us_053/task_001** — Mandatory — shared accessibility wrappers and focus primitives.
- **EP-TECH/us_001/task_001** — Mandatory — React route/screen structure baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/routes/**/*.tsx | Add landmarks, heading structure, and route-level accessibility semantics |
| MODIFY | app/src/features/**/*.tsx | Fix per-screen labels, alt text, tab order, and announcements |
| MODIFY | app/src/pages/**/*.tsx | Correct screen-level focus flow and keyboard access gaps |
| CREATE | app/src/accessibility/screen-audit-matrix.md | Track scan and manual verification status for SCR-001 through SCR-023 |

## Implementation Plan
1. Audit each screen against axe/WAVE and record violations by screen ID.
2. Fix route landmarks, heading hierarchy, and tab order issues per screen.
3. Correct missing labels, alt text, and `aria-*` relationships in screen-specific UIs.
4. Verify modals, drawers, and overlays for screen-specific focus behavior.
5. Check risk, status, and AI-confidence displays for non-color-only communication.
6. Re-run scans and manual keyboard traversal on every screen until critical issues are cleared.
7. Capture screen-by-screen evidence in an audit matrix for merge readiness.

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
│       │           ├── us_053.md
│       │           └── task_001_fe_accessibility_foundations_focus_semantics_and_shared_wrappers.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-001-registration.html
│               ├── wireframe-SCR-002-email-verification.html
│               ├── ...
│               └── wireframe-SCR-023-ai-report.html
├── app/
│   └── src/
│       ├── routes/
│       ├── features/
│       └── pages/
└── README.md
```

> us_053 requires explicit verification across every named screen, not only shared component coverage.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/routes/**/*.tsx | Add route-level landmarks and heading semantics |
| MODIFY | app/src/features/**/*.tsx | Fix per-screen accessibility defects across the 23 screens |
| MODIFY | app/src/pages/**/*.tsx | Correct keyboard traversal and announcements at screen level |
| CREATE | app/src/accessibility/screen-audit-matrix.md | Track SCR-001 to SCR-023 accessibility verification status |

## External References
- https://www.w3.org/WAI/tutorials/page-structure/
- https://wave.webaim.org/
- https://www.w3.org/WAI/ARIA/apg/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [ ] axe or WAVE reports zero WCAG 2.2 AA critical violations on SCR-001 through SCR-023.
- [ ] Keyboard Tab traversal reaches all interactive elements across all screens.
- [ ] Labels, alt text, and `aria-*` relationships are correct on all screen-specific controls.
- [ ] Screen-specific dialogs and overlays trap focus correctly.
- [ ] Non-color-only state communication is verified on screens using risk/status/confidence indicators.
- [ ] Visual comparison completed against wireframes at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Run and record accessibility scans for all 23 screens
- [ ] Fix route landmarks and heading hierarchy gaps
- [ ] Fix per-screen labels, alt text, and announcement issues
- [ ] Fix per-screen keyboard traversal and focus-order issues
- [ ] Validate risk/status/confidence indicators on affected screens
- [ ] Re-run full-screen accessibility audit until critical issues are zero
- [ ] Capture evidence in screen-audit matrix
- [ ] Validate final output against all wireframes before completion
