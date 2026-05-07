---
title: "Task 002 – SCR-017 Conflict Alert Banners and Acknowledgement Flow"
task_id: "task_002"
story_id: "us_039"
epic: "EP-007"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_039 — Critical Conflict Detection and Alert Surfacing
- **Story Location:** .propel/context/tasks/EP-007/us_039/us_039.md
- **Acceptance Criteria:**
  - AC-4: SCR-017 displays high-priority conflict alerts at the top with conflict type, severity, implicated data points, and source citations.
  - AC-5: Explicit `Acknowledge` action updates banner state to dismissed while retaining visibility in conflict history.
- **Requirement Tags:** FR-038, SCR-017, UXR-403, UXR-504
- **Edge Cases:**
  - When conflict checks are unavailable due to local dataset load delay, UI shows non-blocking warning indicating temporary interaction-check unavailability.
  - Conflicts tied to later-corrected medications remain visible in history until manual acknowledgment, with no auto-retraction behavior.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-017-patient-360.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-017 |
| **UXR Requirements** | UXR-403, UXR-504, UXR-302, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md#44-ai-data-badges-uxr-403, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens |

> Conflict alerts are top-priority presentation elements and should not be visually buried beneath standard data cards.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and conflict-alert variants
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + patient profile context | React 18 |
| Backend Dependency | ASP.NET Core conflict APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |
| AI/ML | N/A | — |

> Critical alerts require explicit action and should never auto-dismiss.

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
Implement SCR-017 conflict alert UX so staff immediately sees critical and high-severity medication and diagnosis conflicts, can inspect implicated data points with source citations, and must explicitly acknowledge each conflict to change banner state. The UI must preserve conflict history visibility and avoid any auto-dismiss behavior for critical safety alerts.

This task consumes backend conflict detection and acknowledgement contracts from task_001.

## Dependent Tasks
- **EP-007/us_039/task_001** — Mandatory — conflict detection and acknowledge APIs.
- **EP-007/us_038/task_002** — Recommended — baseline SCR-017 tabbed rendering and citation interactions.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated Staff route shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Render top-of-page conflict banners and history section |
| CREATE | app/src/services/clinicalConflictApi.ts | Fetch and acknowledge conflict records |
| CREATE | app/src/types/clinicalConflict.ts | Define conflict, severity, and acknowledgment contracts |
| CREATE | app/src/components/patient360/ConflictAlertBanner.tsx | High-priority conflict banner with explicit acknowledge action |
| CREATE | app/src/components/patient360/ConflictHistoryPanel.tsx | Retained acknowledged conflict list |
| MODIFY | app/src/components/patient360/DataPointCitationPanel.tsx | Link conflict entries to implicated data-point citations |
| MODIFY | app/src/context/Patient360Context.tsx | Store conflict state and acknowledgment transitions |
| MODIFY | app/src/components/common/InlineAlert.tsx | Support dataset-unavailable warning state |

## Implementation Plan
1. Add conflict API client for active conflict retrieval and acknowledgement mutation.
2. Render critical and high conflict banners at top of SCR-017 before tabbed content.
3. Display conflict type, severity, implicated data points, and source citation links in each banner.
4. Add explicit `Acknowledge` action and update banner to dismissed-state styling post-success.
5. Persist acknowledged items in conflict history panel instead of removing them entirely.
6. Add non-blocking warning banner for interaction-check unavailable state.
7. Keep accessibility and desktop-first readability for high-density clinical alert content.
8. Ensure no automatic dismissal behavior for critical alerts.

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
│       │       └── us_039/
│       │           ├── task_001_be_conflict_detection_pipeline_and_acknowledgement_api.md
│       │           └── us_039.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-017-patient-360.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-017 baseline tabs already exist and this task layers conflict alerts and acknowledgment UX on top.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Add top-priority conflict alert region and history section |
| CREATE | app/src/services/clinicalConflictApi.ts | Add conflict fetch and acknowledge API client |
| CREATE | app/src/types/clinicalConflict.ts | Define conflict alert and history contracts |
| CREATE | app/src/components/patient360/ConflictAlertBanner.tsx | Add conflict banner component with acknowledge action |
| CREATE | app/src/components/patient360/ConflictHistoryPanel.tsx | Add acknowledged conflict history UI |
| MODIFY | app/src/components/patient360/DataPointCitationPanel.tsx | Reuse citation display for conflicted data-point references |
| MODIFY | app/src/context/Patient360Context.tsx | Maintain conflict and acknowledgment state |
| MODIFY | app/src/components/common/InlineAlert.tsx | Add warning state for dataset-unavailable condition |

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
- [ ] SCR-017 shows conflict banners prominently above core profile content
- [ ] Each banner shows conflict type, severity, implicated data points, and source citations
- [ ] `Acknowledge` action updates UI to dismissed state and preserves entry in history
- [ ] Critical alerts do not auto-dismiss without explicit action
- [ ] Dataset-unavailable warning state is visible and non-blocking
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add conflict API client and DTO contracts
- [ ] Add top-priority conflict banner rendering
- [ ] Add implicated data-point citation expansion support
- [ ] Add explicit acknowledge action and dismissed-state transition
- [ ] Add conflict history panel for acknowledged items
- [ ] Add dataset-unavailable warning banner handling
- [ ] Validate accessibility and non-auto-dismiss behavior
- [ ] Validate wireframe alignment and responsive behavior
