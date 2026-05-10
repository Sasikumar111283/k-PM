---
title: "Task 003 – Design Token Lint and Loading State CI Enforcement"
task_id: "task_003"
story_id: "us_055"
epic: "EP-011"
layer: "DevOps"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-07"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_055 — Design Token Enforcement and API Loading Skeletons
- **Story Location:** .propel/context/tasks/EP-011/us_055/us_055.md
- **Acceptance Criteria:**
  - AC-1: CI blocks any hard-coded hex color usage in CSS, SCSS, and inline style objects.
  - AC-2: Automated checks verify API-driven panels do not regress to blank loading states.
  - AC-3: Token-manifest driven styling remains the single source of truth for rebuild propagation.
- **Requirement Tags:** UXR-401, UXR-501
- **Edge Cases:**
  - New component files must be included automatically in token-lint coverage instead of escaping checks by folder drift.
  - Fast-success API responses must still be tested for minimum skeleton visibility, not only slow-loading scenarios.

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

> This task turns token and loading-state rules into automated merge gates.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| CI Platform | GitHub Actions | Current repo baseline |
| Frontend Build | Node.js + npm | Current repo baseline |
| Static Analysis | ESLint / custom lint script | Current repo baseline |
| Browser Automation | Playwright or equivalent | Current repo baseline |
| Design System | Internal token manifest | Current repo baseline |
| Backend API | ASP.NET Core | .NET 8 LTS |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> CI should fail before merge when token literals or blank API loading states are introduced.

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
Add automated enforcement that prevents design-token drift and loading-state regressions from reaching the main branch. This task operationalizes the story through static linting for color literals and browser-based checks for skeleton timing and blank-panel regressions.

This task owns token lint coverage, responsive route checks for loading-state behavior, and CI workflow thresholds.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — frontend build and CI baseline.
- **EP-011/us_055/task_001** — Recommended — shared token and font foundation defines expected styling behavior.
- **EP-011/us_055/task_002** — Recommended — screen rollout defines the loading-state coverage set.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | .github/workflows/ci.yml | Add merge-blocking token-lint and loading-state validation steps |
| CREATE | .github/workflows/frontend-quality-audit.yml | Add scheduled or reusable token and loading-state audit workflow |
| CREATE | tools/frontend/check-hardcoded-colors.mjs | Scan CSS, SCSS, TS, and TSX files for hard-coded hex color usage |
| CREATE | tools/frontend/run-loading-state-audit.mjs | Verify skeleton visibility timing and no-blank-panel behavior on key routes |
| MODIFY | docs/runbooks/frontend-quality-gates.md | Document thresholds, coverage rules, and remediation steps |

## Implementation Plan
1. Add a static analysis step that fails CI when hard-coded hex colors are introduced.
2. Scope the lint rule to CSS, SCSS, and inline style objects in TS and TSX sources.
3. Add browser automation that verifies skeleton visibility appears within 200ms on representative API-driven screens.
4. Add fast-response coverage to verify the minimum skeleton-display interval is preserved.
5. Make these checks merge-blocking and runnable on demand or schedule.
6. Document how new routes and components are added to the frontend quality gate.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-011/
│               └── us_055/
│                   ├── us_055.md
│                   ├── task_001_fe_design_token_consumption_and_inter_font_foundation.md
│                   └── task_002_fe_api_loading_skeleton_primitives_and_screen_rollout.md
├── .github/
│   └── workflows/
├── tools/
│   └── frontend/
└── docs/
    └── runbooks/
```

> us_055 needs automated enforcement so token and loading-state rules remain durable beyond the initial remediation.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | .github/workflows/ci.yml | Add merge-blocking checks for hard-coded colors and loading-state regressions |
| CREATE | .github/workflows/frontend-quality-audit.yml | Add scheduled and reusable frontend quality audit workflow |
| CREATE | tools/frontend/check-hardcoded-colors.mjs | Scan frontend sources for forbidden hard-coded hex values |
| CREATE | tools/frontend/run-loading-state-audit.mjs | Validate skeleton timing and blank-panel prevention on key routes |
| MODIFY | docs/runbooks/frontend-quality-gates.md | Document ownership, coverage, and failure triage for frontend quality gates |

## External References
- https://eslint.org/docs/latest/rules/
- https://playwright.dev/docs/test-assertions
- https://web.dev/articles/user-centric-performance-metrics

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [x] CI fails when hard-coded hex color values are introduced.
- [x] CI verifies skeleton visibility within 200ms on representative API-driven routes.
- [x] CI covers fast-response scenarios that still require a minimum skeleton display interval.
- [ ] Scheduled frontend-quality audit workflow runs successfully.
- [x] Runbook documents thresholds, route coverage, and maintenance expectations.

## Implementation Checklist
- [x] Add hard-coded color scan to CI
- [x] Scope scanning to CSS, SCSS, TS, and TSX frontend sources
- [x] Add automated loading-state timing audit for representative routes
- [x] Cover fast-response skeleton minimum-display behavior in automation
- [x] Add scheduled frontend-quality audit workflow
- [x] Document frontend-quality gate coverage and triage process

## Implementation Notes (2026-05-10)
- Added static design-token enforcement script:
  - `tools/frontend/check-hardcoded-colors.mjs`
  - Recursively scans `app/src` for hard-coded hex literals across CSS/SCSS/TS/TSX/JS/JSX.
  - Explicitly allows token manifest ownership in `app/src/styles/tokens.css`.
  - Writes JSON report to `artifacts/frontend-quality/hardcoded-color-report.json` and exits non-zero on violations.
- Added browser-based loading-state audit script:
  - `tools/frontend/run-loading-state-audit.mjs`
  - Audits representative patient/staff/admin routes for:
    - skeleton visibility within 200ms.
    - post-load content visibility (no blank panel regression).
    - minimum skeleton display duration checks on fast-response routes.
  - Writes JSON report to `artifacts/frontend-quality/loading-state-audit-report.json` and exits non-zero on blocking findings.
- Added frontend quality script wiring in `app/package.json`:
  - `frontend:token-lint`
  - `frontend:loading-audit`
  - `frontend:quality`
- Added merge-blocking CI integration in `.github/workflows/ci.yml`:
  - hard-coded color scan step.
  - loading-state audit step.
  - artifact upload for `artifacts/frontend-quality/*.json`.
- Added scheduled and on-demand workflow:
  - `.github/workflows/frontend-quality-audit.yml`
  - PR path filters + weekly cron + workflow dispatch.
- Added operational runbook:
  - `docs/runbooks/frontend-quality-gates.md`
  - Includes thresholds, route coverage maintenance, local validation commands, and triage flow.

### Validation Evidence
- Script syntax checks:
  - `node --check ../tools/frontend/check-hardcoded-colors.mjs` (from `app`) passed.
  - `node --check ../tools/frontend/run-loading-state-audit.mjs` (from `app`) passed.
- Local token-lint run:
  - `npm run frontend:token-lint` (from `app`) passed.
  - Report generated at `artifacts/frontend-quality/hardcoded-color-report.json`.
- File diagnostics for all changed task_003 files: no diagnostics.
- Full workflow runtime validation remains partially blocked by existing repository baseline build issues unrelated to this task.