---
title: "Task 003 – Accessibility Audit and Contrast CI Enforcement"
task_id: "task_003"
story_id: "us_053"
epic: "EP-011"
layer: "DevOps"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-07"
last_updated: "2026-05-10"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_053 — WCAG 2.2 AA Compliance Across All Screens
- **Story Location:** .propel/context/tasks/EP-011/us_053/us_053.md
- **Acceptance Criteria:**
  - AC-1: Automated accessibility scans block merge when critical WCAG AA violations exist.
  - AC-2: Focus-visible and contrast regressions are caught before merge.
  - AC-3: Design-token contrast failures fail the build.
- **Requirement Tags:** UXR-201, UXR-203, UXR-205
- **Edge Cases:**
  - Third-party component regressions must be detected by CI even when manual spot checks miss them.
  - Token palette updates must be validated centrally rather than relying on designer review alone.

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

> This task operationalizes accessibility rules in CI; it does not introduce user-facing screens.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| CI Platform | GitHub Actions | Current repo baseline |
| Frontend Build | Node.js + npm | Current repo baseline |
| Accessibility Audit | axe / Lighthouse / Playwright or equivalent | Current repo baseline |
| Token Validation | Contrast-check script | Current repo baseline |
| Design System | Internal design tokens | Current repo baseline |
| Backend API | ASP.NET Core | .NET 8 LTS |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> CI should fail fast on accessibility regressions instead of deferring them to manual review.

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
Add CI enforcement for accessibility and contrast so WCAG 2.2 AA regressions are blocked automatically. This task turns the story’s scan and token-contrast requirements into repeatable merge gates.

This task owns automated screen-scan integration, color-contrast token validation, and pipeline thresholds for merge blocking.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — SPA build/test baseline.
- **EP-011/us_053/task_001** — Recommended — shared focus and token changes feed contrast checks.
- **EP-011/us_053/task_002** — Recommended — screen audit coverage provides target list for automation.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | .github/workflows/ci.yml | Add accessibility scan and contrast validation steps |
| CREATE | .github/workflows/accessibility-audit.yml | Run scheduled or PR accessibility audits across key routes |
| CREATE | tools/accessibility/check-color-contrast.mjs | Validate token contrast pairs against WCAG AA thresholds |
| CREATE | tools/accessibility/run-screen-audit.mjs | Execute automated scan suite for SCR-001 through SCR-023 routes |
| MODIFY | docs/runbooks/accessibility-gates.md | Document thresholds, triage, and waiver process |

## Implementation Plan
1. Add CI step that runs automated accessibility audits across the screen inventory.
2. Fail CI when critical WCAG AA issues are detected.
3. Add color-token contrast checker for required design-system pairs.
4. Fail CI when focus or text contrast pairs violate thresholds.
5. Add scheduled audit workflow to catch regressions outside active feature work.
6. Document remediation and exception governance for failed accessibility gates.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-011/
│               └── us_053/
│                   ├── us_053.md
│                   ├── task_001_fe_accessibility_foundations_focus_semantics_and_shared_wrappers.md
│                   └── task_002_fe_all_screen_accessibility_remediation_and_keyboard_traversal.md
├── .github/
│   └── workflows/
├── tools/
│   └── accessibility/
└── docs/
    └── runbooks/
```

> us_053 requires automated enforcement so accessibility compliance remains durable after remediation.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | .github/workflows/ci.yml | Add merge-blocking accessibility and contrast validation steps |
| CREATE | .github/workflows/accessibility-audit.yml | Add scheduled and reusable accessibility audit workflow |
| CREATE | tools/accessibility/check-color-contrast.mjs | Validate WCAG AA contrast ratios for design tokens |
| CREATE | tools/accessibility/run-screen-audit.mjs | Execute automated audit route coverage for the 23 screens |
| MODIFY | docs/runbooks/accessibility-gates.md | Document accessibility gate usage and remediation flow |

## External References
- https://www.w3.org/WAI/WCAG22/Understanding/
- https://playwright.dev/docs/accessibility-testing
- https://www.deque.com/axe/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [x] CI fails when critical WCAG AA accessibility issues are introduced.
- [x] Contrast validation fails when design-token pairs drop below required thresholds.
- [x] Automated audit covers the 23-screen inventory or its mapped route equivalents.
- [ ] Scheduled accessibility audit workflow runs successfully.
- [x] Runbook documents thresholds, ownership, and waiver process.

## Validation Notes
- Local contrast validation passes using `npm --prefix app run a11y:contrast`.
- `app/src/components/admin/DeactivateUserModal.tsx` syntax issue was fixed, but production build remains blocked by additional pre-existing TypeScript errors in unrelated files (for example: `src/components/ops/AiPipelineAlertBanner.tsx`, `src/context/Patient360Context.tsx`, `src/context/StaffDashboardContext.tsx`, `src/hooks/useAutoRefresh.ts`, `src/pages/intake/*`).
- Local screen-audit script execution succeeded against a running local app endpoint, producing `app/artifacts/accessibility/screen-audit-report.json` with coverage for SCR-001 through SCR-023 and `withBlockingViolations: 0`.
- Scheduled workflow execution status will be confirmed after the frontend build issue is resolved.

## Implementation Checklist
- [x] Add automated accessibility audit step to CI
- [x] Configure merge-blocking threshold for critical WCAG issues
- [x] Add design-token color contrast validation script
- [x] Add scheduled accessibility audit workflow
- [x] Map 23 screens to automated audit coverage set
- [x] Document accessibility gate triage and exceptions
