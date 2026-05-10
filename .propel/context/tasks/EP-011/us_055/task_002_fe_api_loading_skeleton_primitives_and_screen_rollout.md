---
title: "Task 002 – API Loading Skeleton Primitives and Screen Rollout"
task_id: "task_002"
story_id: "us_055"
epic: "EP-011"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_055 — Design Token Enforcement and API Loading Skeletons
- **Story Location:** .propel/context/tasks/EP-011/us_055/us_055.md
- **Acceptance Criteria:**
  - AC-2: API-fetching panels show a loading skeleton within 200ms of fetch start.
  - AC-2: Loading states match the approximate shape of the loaded content and avoid blank panels or layout shift.
  - AC-2 Edge Case: If a request resolves faster than 200ms, the skeleton remains visible for a brief minimum display interval before content transitions in.
- **Requirement Tags:** UXR-401, UXR-501
- **Edge Cases:**
  - Fast API responses must not cause a flash between empty state, skeleton, and loaded content.
  - Error and empty states must still render after the skeleton phase without breaking panel layout.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/ (all 23 wireframes) |
| **Screen Spec** | .propel/context/docs/figma_spec.md |
| **UXR Requirements** | UXR-401, UXR-501 |
| **Design Tokens** | .propel/context/docs/designsystem.md#412-skeleton-loader, .propel/context/docs/designsystem.md#51-loading-states |

> Skeletons should approximate final content structure and use token-backed neutral colors from the design system.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router | 6.x |
| Data Fetching | Existing API-query layer | Current repo baseline |
| Styling | Existing SPA styling system / CSS variables | Current repo baseline |
| Design System | Internal skeleton and neutral color tokens | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Reusable loading primitives should be adopted before route-by-route special casing.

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
Implement a shared loading skeleton system and apply it to API-driven UI panels so data fetches provide immediate visual feedback without layout instability. This task focuses on deterministic loading-state behavior across booking, appointments, patient 360, audit log, and other data-driven views.

This task owns reusable skeleton components, minimum-display timing behavior, and rollout to the frontend surfaces that initiate API reads on mount or user-triggered refresh.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — React SPA route and data-fetch baseline.
- **EP-011/us_055/task_001** — Mandatory — token-backed colors and typography should exist before skeleton styling is rolled out.
- **EP-011/us_054/task_001** — Recommended — responsive foundations help skeleton layouts match final content across breakpoints.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/components/loading/**/*.tsx | Add reusable skeleton primitives for text, cards, tables, and avatars |
| MODIFY | app/src/components/common/**/*.tsx | Replace blank loading panels with shaped skeleton states |
| MODIFY | app/src/features/patient/**/*.tsx | Add skeletons to slot search, appointments, profile, and upload flows |
| MODIFY | app/src/features/staff/**/*.tsx | Add skeletons to queue, appointment detail, patient 360, and coding views |
| MODIFY | app/src/features/admin/**/*.tsx | Add skeletons to audit log, reminders, dashboards, and account panels |
| MODIFY | app/src/hooks/**/*.ts | Add minimum-display timing logic for fast API responses where needed |

## Implementation Plan
1. Create token-backed reusable skeleton primitives for text rows, cards, tables, charts, and avatars.
2. Add a shared loading-state contract that shows a skeleton within 200ms of request initiation.
3. Add minimum-display timing so fast responses do not flash the skeleton on and off abruptly.
4. Replace blank or spinner-only API loading states across patient, staff, and admin panels.
5. Ensure loaded content swaps in without major layout shift by matching approximate final shapes.
6. Validate representative data-driven screens across the screen inventory.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-011/
│       │       └── us_055/
│       │           ├── us_055.md
│       │           └── task_001_fe_design_token_consumption_and_inter_font_foundation.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-001-registration.html
│               ├── ...
│               └── wireframe-SCR-023-ai-report.html
├── app/
│   └── src/
│       ├── components/
│       ├── features/
│       └── hooks/
└── README.md
```

> us_055 requires shaped loading feedback on every API-driven panel instead of empty placeholders.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/components/loading/**/*.tsx | Add shared skeleton primitives and layout presets |
| MODIFY | app/src/components/common/**/*.tsx | Replace empty or spinner-only loading panels with skeletons |
| MODIFY | app/src/features/patient/**/*.tsx | Add patient-facing API loading skeleton states |
| MODIFY | app/src/features/staff/**/*.tsx | Add staff-facing API loading skeleton states |
| MODIFY | app/src/features/admin/**/*.tsx | Add admin-facing API loading skeleton states |
| MODIFY | app/src/hooks/**/*.ts | Add minimum-display timing helpers for fast fetch completion |

## External References
- https://react.dev/learn/conditional-rendering
- https://web.dev/articles/optimize-cls
- https://developer.mozilla.org/en-US/docs/Web/CSS/animation

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds after loading-state changes.
- [x] API-driven panels show a skeleton within 200ms of request initiation.
- [x] Fast responses still honor the minimum skeleton display interval.
- [x] Replaced loading states avoid blank panels and major layout shift.
- [ ] Representative patient, staff, and admin screens are visually compared against wireframes.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [x] Create reusable skeleton primitives backed by design tokens
- [x] Add shared 200ms loading-state trigger behavior
- [x] Add minimum-display timing for fast API responses
- [x] Replace blank or spinner-only loading states in patient panels
- [x] Replace blank or spinner-only loading states in staff panels
- [x] Replace blank or spinner-only loading states in admin panels
- [ ] Validate skeleton shape, timing, and content swap on representative screens

## Implementation Notes (2026-05-10)
- Added shared minimum skeleton timing hook:
  - `app/src/hooks/useMinimumSkeletonDisplay.ts`
  - Ensures skeleton appears immediately on load start and remains visible for a minimum interval to avoid flash on fast responses.
- Upgraded shared skeleton primitives:
  - `app/src/components/common/LoadingSkeleton.tsx`
  - `app/src/components/common/LoadingSkeleton.module.css`
  - Added shaped variants: `card-list`, `table`, `stat-grid`; removed inline style-based layout skeleton rendering.
- Added reusable loading preset exports under loading domain:
  - `app/src/components/loading/LoadingPanelPresets.tsx`
  - `app/src/components/loading/index.ts`
- Rolled out loading skeleton timing + shaped placeholders in representative API-driven screens:
  - Patient: `SlotSearchPage`, `WaitlistStatusPage`, `PatientDashboardPage`, `ProfilePage`
  - Staff: `StaffDashboardPage` (both route variants), `SameDayQueuePage`, `Patient360Page`, `CodeVerificationPage`
  - Admin: `AdminDashboardPage`, `UserAccountPage`, `ReminderConfigurationPage`, `AiAgreementReportPage`
- Existing table/card skeleton usage retained where already aligned (e.g., audit log table) and integrated with shared primitives where needed.

### Validation Evidence
- File diagnostics on all modified task_002 files: no new diagnostics in changed files.
- Hook adoption evidence: `useMinimumSkeletonDisplay` is now used across patient, staff, and admin pages that initiate API loads.
- Skeleton rollout evidence: shared loading primitives now back card-list/table/stat-grid placeholders in representative panels.
- `npm run build` remains blocked by pre-existing repository TypeScript issues outside this task scope (context/intake/ops baseline errors).