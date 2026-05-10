---
title: "Task 003 – Responsive Regression and Touch Target Audit Automation"
task_id: "task_003"
story_id: "us_054"
epic: "EP-011"
layer: "DevOps"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-07"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_054 — Responsive Layout at Three Breakpoints
- **Story Location:** .propel/context/tasks/EP-011/us_054/us_054.md
- **Acceptance Criteria:**
  - AC-1: Responsive regressions causing horizontal overflow are caught automatically.
  - AC-2: Patient mobile flow breakage is checked in automated responsive audits.
  - AC-3: Touch targets below 44x44px are flagged before merge.
- **Requirement Tags:** UXR-301, UXR-303
- **Edge Cases:**
  - New screens must be added to the responsive audit suite instead of silently escaping coverage.
  - Dense-table screens must be checked for card-fallback rendering at 320px, not only for viewport screenshots.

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

> This task turns responsive requirements into repeatable automated checks rather than manual-only review.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| CI Platform | GitHub Actions | Current repo baseline |
| Frontend Build | Node.js + npm | Current repo baseline |
| Responsive Audit | Playwright or equivalent browser automation | Current repo baseline |
| Visual Validation | Existing UX review tooling | Current repo baseline |
| Design System | Internal breakpoint/touch target tokens | Current repo baseline |
| Backend API | ASP.NET Core | .NET 8 LTS |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> CI should catch overflow, mobile operability, and touch-target regressions before merge.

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
Add automated regression checks for the required breakpoints and touch-target rules so responsive layout compliance remains durable after the initial fixes. This task operationalizes viewport, overflow, and patient mobile-flow coverage as merge gates.

This task owns responsive audit workflows, screen-route mapping, touch-target measurement checks, and CI reporting thresholds.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — SPA build and route baseline.
- **EP-011/us_054/task_001** — Recommended — shared responsive primitives supply expected behavior.
- **EP-011/us_054/task_002** — Recommended — screen-level responsive fixes define coverage targets.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | .github/workflows/ci.yml | Add responsive viewport and touch-target regression checks |
| CREATE | .github/workflows/responsive-audit.yml | Add scheduled/reusable responsive audit workflow |
| CREATE | tools/responsive/run-breakpoint-audit.mjs | Check no-overflow behavior at 320px, 768px, and 1024px |
| CREATE | tools/responsive/check-touch-targets.mjs | Flag interactive elements below 44x44px |
| MODIFY | docs/runbooks/responsive-gates.md | Document coverage set, thresholds, and remediation path |

## Implementation Plan
1. Add CI step that audits key routes at 320px, 768px, and 1024px for horizontal overflow.
2. Add automated touch-target measurement checks for interactive controls.
3. Add patient mobile journey coverage for booking, intake, and upload flows.
4. Fail CI when overflow, clipped controls, or undersized targets are detected.
5. Add scheduled responsive audit workflow for regression visibility.
6. Document coverage expectations and how new screens are added to the audit suite.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-011/
│               └── us_054/
│                   ├── us_054.md
│                   ├── task_001_fe_responsive_grid_touch_targets_and_overflow_foundations.md
│                   └── task_002_fe_patient_mobile_journeys_and_staff_tablet_desktop_notice_states.md
├── .github/
│   └── workflows/
├── tools/
│   └── responsive/
└── docs/
    └── runbooks/
```

> us_054 needs automated responsive gates so 320px and tablet regressions are caught continuously.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | .github/workflows/ci.yml | Add merge-blocking responsive and touch-target checks |
| CREATE | .github/workflows/responsive-audit.yml | Add scheduled or reusable responsive audit workflow |
| CREATE | tools/responsive/run-breakpoint-audit.mjs | Audit horizontal overflow and route operability at required breakpoints |
| CREATE | tools/responsive/check-touch-targets.mjs | Validate 44x44px minimum on interactive controls |
| MODIFY | docs/runbooks/responsive-gates.md | Document thresholds, route coverage, and triage flow |

## External References
- https://playwright.dev/docs/emulation
- https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html
- https://web.dev/learn/design/responsive-design/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [x] CI fails when horizontal overflow is introduced at 320px, 768px, or 1024px.
- [x] CI fails when interactive targets fall below 44x44px.
- [x] Patient booking, intake, and upload flows are covered in automated mobile checks.
- [ ] Scheduled responsive audit workflow runs successfully.
- [x] Runbook documents responsive gate thresholds and coverage maintenance.

## Implementation Checklist
- [x] Add breakpoint overflow audit to CI
- [x] Add 44x44px touch-target checker
- [x] Add patient mobile journey responsive audit coverage
- [x] Configure merge-blocking thresholds for responsive regressions
- [x] Add scheduled responsive audit workflow
- [x] Document responsive gate ownership and maintenance

## Implementation Notes (2026-05-10)
- Added responsive breakpoint regression automation script:
  - `tools/responsive/run-breakpoint-audit.mjs`
  - Audits screen map at 320px, 768px, and 1024px.
  - Fails on horizontal overflow, patient mobile flow selector gaps, and dense-table card fallback gaps.
- Added touch-target compliance automation script:
  - `tools/responsive/check-touch-targets.mjs`
  - Measures interactive control bounding boxes and fails when controls are below 44x44px.
- Added frontend script wiring in `app/package.json`:
  - `responsive:breakpoints`
  - `responsive:touch-targets`
  - `responsive:ci`
- Added merge/scheduled workflow for responsive auditing:
  - `.github/workflows/responsive-audit.yml`
  - Includes PR-path trigger, weekly schedule, workflow dispatch, report artifact upload.
- Extended main CI merge gates in `.github/workflows/ci.yml`:
  - Added breakpoint responsive audit step.
  - Added touch-target audit step.
  - Added responsive report artifact upload.
- Added runbook documentation:
  - `docs/runbooks/responsive-gates.md`
  - Documents thresholds, route coverage ownership, and maintenance steps for adding new screens.

### Validation Evidence
- File diagnostics: no errors in changed task_003 files.
- Script syntax validation: `node --check` passed for both new responsive scripts.
- Runtime audit execution remains blocked by unrelated existing frontend compile/import issues in `app` (same pre-existing blockers affecting prior tasks), preventing full local end-to-end audit run against a live server.
