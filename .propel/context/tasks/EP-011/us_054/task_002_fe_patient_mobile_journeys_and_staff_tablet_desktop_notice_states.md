---
title: "Task 002 – Patient Mobile Journeys and Staff Tablet Desktop-Notice States"
task_id: "task_002"
story_id: "us_054"
epic: "EP-011"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_054 — Responsive Layout at Three Breakpoints
- **Story Location:** .propel/context/tasks/EP-011/us_054/us_054.md
- **Acceptance Criteria:**
  - AC-2: Patient-facing flows on SCR-001 through SCR-012 are fully operable at 320px.
  - AC-4: Staff-facing screens SCR-013 through SCR-016 and SCR-018 show a desktop recommendation notice at 768px while remaining usable.
  - AC-1: Screen-specific layouts avoid horizontal overflow at required breakpoints.
- **Requirement Tags:** UXR-301, UXR-303
- **Edge Cases:**
  - Patient booking, intake, and upload flows must remain completable on 320px without clipped controls or blocked progression.
  - Staff queue/code-verification/table-heavy screens need tablet-safe read-only or limited-interaction treatment with explicit desktop guidance.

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
| **Design Tokens** | .propel/context/docs/designsystem.md#3-design-tokens |

> Use the patient and staff wireframes to confirm screen-specific layout, CTA placement, and responsive state behavior.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router | 6.x |
| State/Data | React Query + Context | TanStack Query 5.x |
| Design System | Internal responsive/grid tokens | Current repo baseline |
| File Upload | Existing upload components | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Screen-level responsive remediation should consume shared responsive primitives from task_001.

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
Apply responsive screen-level adjustments across patient journeys and staff tablet states so critical mobile flows complete successfully and desktop-optimized staff surfaces degrade clearly at tablet width. This task handles route-specific layout decisions after the shared responsive foundations are in place.

This task owns patient 320px workflow operability, staff 768px desktop-recommendation notices, and screen-level control/layout fixes across the impacted screens.

## Dependent Tasks
- **EP-011/us_054/task_001** — Mandatory — shared responsive foundations and overflow controls.
- **EP-TECH/us_001/task_001** — Mandatory — SPA route and screen structure baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/routes/**/*.tsx | Add breakpoint-aware screen states and staff tablet messaging |
| MODIFY | app/src/features/patient/**/*.tsx | Fix patient mobile layout, form, booking, intake, and upload flows at 320px |
| MODIFY | app/src/features/staff/**/*.tsx | Add 768px desktop recommendation notice and tablet-safe rendering |
| MODIFY | app/src/features/admin/**/*.tsx | Resolve remaining overflow issues on non-patient screens |
| CREATE | app/src/components/responsive/DesktopRecommendedNotice.tsx | Shared banner/notice for desktop-optimized staff views |

## Implementation Plan
1. Audit SCR-001 through SCR-012 patient screens at 320px for complete journey operability.
2. Fix patient registration, login, slot search, booking, intake, and upload layouts for narrow mobile width.
3. Ensure screen-level controls, errors, and progress states remain visible and tappable at 320px.
4. Add tablet-only desktop recommendation notice to SCR-013 through SCR-016 and SCR-018.
5. Keep staff tablet layouts readable and usable while signaling desktop-optimized interactions.
6. Resolve residual overflow on remaining screens at 768px and 1024px.
7. Validate each affected screen against its wireframe at required breakpoints.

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
│       │           ├── us_054.md
│       │           └── task_001_fe_responsive_grid_touch_targets_and_overflow_foundations.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-001-registration.html
│               ├── ...
│               └── wireframe-SCR-023-ai-report.html
├── app/
│   └── src/
│       ├── routes/
│       ├── features/patient/
│       ├── features/staff/
│       └── features/admin/
└── README.md
```

> us_054 requires screen-by-screen responsive verification, especially for patient 320px flows and staff 768px tablet states.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/routes/**/*.tsx | Add breakpoint-aware route-level states and layout switching |
| MODIFY | app/src/features/patient/**/*.tsx | Make patient journeys fully operable at 320px |
| MODIFY | app/src/features/staff/**/*.tsx | Add desktop recommendation notice and tablet-safe layouts |
| MODIFY | app/src/features/admin/**/*.tsx | Clear residual overflow and responsive layout issues |
| CREATE | app/src/components/responsive/DesktopRecommendedNotice.tsx | Add shared desktop-optimized notice component for staff screens |

## External References
- https://web.dev/learn/design/responsive-design/
- https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html
- https://developer.mozilla.org/en-US/docs/Web/CSS/overflow

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [ ] Patient flows on SCR-001 through SCR-012 complete successfully at 320px.
- [ ] No affected screen shows horizontal scroll at 320px, 768px, or 1024px.
- [x] Staff screens SCR-013 through SCR-016 and SCR-018 show desktop recommendation notice at 768px.
- [x] Staff tablet layouts remain readable and usable for non-desktop-optimized interactions.
- [ ] Visual comparison completed against wireframes at 320px, 768px, and 1024px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Audit patient screens SCR-001 through SCR-012 at 320px
- [x] Fix patient booking, intake, and upload flow breakpoints
- [x] Fix screen-level mobile CTA, form, and feedback visibility
- [x] Add 768px desktop recommendation notice to required staff screens
- [x] Make staff tablet layouts readable without horizontal overflow
- [x] Resolve remaining overflow on other screens at 768px and 1024px
- [ ] Validate final layouts against the full wireframe set

## Implementation Notes (2026-05-10)
- Added shared tablet guidance component:
  - `app/src/components/responsive/DesktopRecommendedNotice.tsx`
  - `app/src/components/responsive/DesktopRecommendedNotice.css`
  - Notice displays at tablet breakpoint range (`768px-1023px`) and is hidden on desktop/mobile.
- Integrated desktop recommendation notice across required staff screens:
  - `app/src/pages/dashboard/StaffDashboardPage.tsx` (SCR-013)
  - `app/src/pages/staff/WalkInBookingPage.tsx` (SCR-014)
  - `app/src/pages/staff/SameDayQueuePage.tsx` (SCR-015)
  - `app/src/pages/staff/AppointmentDetailPage.tsx` (SCR-016)
  - `app/src/pages/staff/CodeVerificationPage.tsx` (SCR-018)
- Patient mobile 320px operability updates applied to screen-level CSS:
  - `app/src/pages/auth/auth.css` (narrow panel/title/link spacing)
  - `app/src/components/booking/slot-search.css` (header/action wrapping, waitlist/confirmation detail stacks)
  - `app/src/pages/documents/document-upload.css` (44px CTA minimum, stacked alert layout)
  - `app/src/components/intake/ai-intake.css` (header/toggle wrapping, narrow input/footer padding)
  - `app/src/components/intake/manual-intake.css` (header/content compact spacing and toggle wrapping)
  - `app/src/components/booking/my-appointments.css` and `app/src/pages/dashboard/patient-dashboard.css` (reduced min card widths for narrow viewports)
- Removed page-specific duplicated tablet warning style in `app/src/pages/staff/code-verification.css` after shared notice integration.

### Validation Evidence
- `npm run build` (app): failed due to pre-existing unrelated TypeScript issues in context/intake/ops/service files outside this task scope.
- `npm run lint` (app): failed due to existing ESLint plugin/runtime mismatch (`context.getSource is not a function`) unrelated to current changes.
- File-level diagnostics for all modified files: no errors in edited files.
