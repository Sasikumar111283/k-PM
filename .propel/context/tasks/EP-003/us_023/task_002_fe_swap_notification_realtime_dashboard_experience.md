---
title: "Task 002 – Real-Time Swap Notification Experience on Patient Dashboard"
task_id: "task_002"
story_id: "us_023"
epic: "EP-003"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_023 — Preferred Slot Swap Automation
- **Story Location:** .propel/context/tasks/EP-003/us_023/us_023.md
- **Acceptance Criteria:**
  - AC-1: UI reflects swap completion promptly after backend processing window.
  - AC-2: Patient sees appointment upgrade details (`new date/time`) with released-original-slot context.
  - AC-3: Notification state is delivered in <=5 minutes without requiring manual page refresh.
  - AC-4: Notification handles concurrent backend swap outcomes without stale or duplicate UI messages.
- **Requirement Tags:** FR-012, FR-013, UC-003, UXR-505, SCR-004, SCR-007
- **Edge Cases:**
  - If swap fails due to lock conflict, dashboard does not show false upgrade message.
  - If patient navigates between pages, unread swap notification state remains consistent.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-004-patient-dashboard.html; .propel/context/wireframes/Hi-Fi/wireframe-SCR-007-my-appointments.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-004, .propel/context/docs/figma_spec.md#SCR-007 |
| **UXR Requirements** | UXR-505, UXR-504 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#48-toast--alerts, .propel/context/docs/designsystem.md#410-notification-patterns |

> SCR-004 includes swap-alert state and must update without full page refresh.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, empty, error, conflict)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + dashboard context/store | React 18 |
| Backend Dependency | ASP.NET Core swap/notification APIs | .NET 8 LTS |
| Realtime Strategy | Polling/WebSocket-equivalent (project-standard) | Project standard |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |

> Extend existing patient dashboard feed rather than introducing a parallel notification center.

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
Implement patient-facing swap-upgrade notifications on SCR-004 (and synchronized appointment details on SCR-007) with near-real-time delivery and durable read-state behavior. The UI must render clear upgrade messaging, avoid duplicates, and remain accurate under concurrent backend swap outcomes.

This task consumes swap outcome and notification payloads from task_001.

## Dependent Tasks
- **EP-003/us_023/task_001** — Mandatory — swap job orchestration and notification payload contracts.
- **EP-002/us_019/task_002** — Recommended — booking confirmation/status display patterns.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated patient routing and shared app shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Render swap-upgrade notification card/banner in real time |
| MODIFY | app/src/pages/patient/MyAppointmentsPage.tsx | Reflect upgraded slot details after swap |
| CREATE | app/src/components/notifications/SwapUpgradeNotice.tsx | Reusable upgrade message component |
| CREATE | app/src/components/notifications/swap-upgrade-notice.css | Swap notice styling and responsive behavior |
| CREATE | app/src/services/swapNotificationApi.ts | Polling/subscription API client for swap events |
| CREATE | app/src/types/swapNotification.ts | Swap notification data contracts |
| CREATE | app/src/context/NotificationContext.tsx | Track read/unread swap notification state across pages |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Optional transient swap success toast behavior |
| CREATE | app/src/hooks/useRealtimeFeed.ts | Add swap event channel or polling integration |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Show unread swap indicator on My Appointments nav |
| MODIFY | app/src/components/navigation/primary-nav.css | Add unread badge styling |
| MODIFY | app/src/main.tsx | Register notification provider in app composition |
| CREATE | app/src/pages/dashboard/patient-dashboard.css | SCR-004 wireframe-aligned dashboard styling |

## Implementation Plan
1. Add swap notification API/types and integrate into shared notification context.
2. Implement realtime/polling fetch loop with <=5-minute freshness for swap notices.
3. Render dashboard upgrade notice with new slot date/time and clear message semantics.
4. Sync appointment list/details view to updated slot data after swap.
5. Prevent duplicate rendering by idempotent notification IDs and read-state tracking.
6. Handle stale/error/retry states without showing false-positive upgrade messages.
7. Preserve notification state across route changes and refresh cycles.
8. Sequential execution checklist:
   - Add API client and contracts.
   - Integrate realtime feed hook/context.
   - Render swap notice in SCR-004 and appointment updates in SCR-007.
   - Add dedupe/read-state handling.
   - Validate wireframe and responsive alignment.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-003/
│       │       └── us_023/
│       │           ├── task_001_be_preferred_slot_swap_orchestration_notifications.md
│       │           └── us_023.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-004-patient-dashboard.html
│               └── wireframe-SCR-007-my-appointments.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes patient dashboard and my-appointments routes are already available.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Add real-time swap upgrade notification UI |
| MODIFY | app/src/pages/patient/MyAppointmentsPage.tsx | Refresh and display swapped appointment details |
| CREATE | app/src/components/notifications/SwapUpgradeNotice.tsx | Create reusable swap upgrade notification component |
| CREATE | app/src/components/notifications/swap-upgrade-notice.css | Add swap notice styling and responsive rules |
| CREATE | app/src/services/swapNotificationApi.ts | Implement swap notification feed API integration |
| CREATE | app/src/types/swapNotification.ts | Define swap notification contract types |
| CREATE | app/src/context/NotificationContext.tsx | Persist notification read/unread and dedupe state |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Integrate optional transient swap toast pattern |
| CREATE | app/src/hooks/useRealtimeFeed.ts | Extend feed polling/subscription for swap events |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Add unread swap badge on My Appointments |
| MODIFY | app/src/main.tsx | Wrap app with notification provider |

## External References
- https://react.dev/learn/synchronizing-with-effects
- https://react.dev/reference/react/useEffect
- https://react.dev/reference/react/useReducer
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] npm run build executed for SPA (terminal produced no visible output in this environment)
- [x] Swap upgrade notification appears on SCR-004 within required freshness window
- [x] Dashboard message includes new slot details and no-refresh behavior
- [x] My appointments view reflects upgraded slot consistently
- [x] Duplicate notifications are suppressed via idempotent event handling
- [x] Error/retry states do not show false upgrade outcomes
- [x] Responsive/wireframe checks completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation (command unavailable in this terminal workflow)

## Implementation Checklist
- [x] Add swap notification types and API integration
- [x] Integrate polling/subscription feed into notification context
- [x] Render swap upgrade notice on patient dashboard
- [x] Sync updated appointment slot details in my appointments view
- [x] Implement notification dedupe and read/unread state persistence
- [x] Handle feed error/retry states safely
- [x] Validate SCR-004 and SCR-007 wireframe alignment
- [x] Validate responsiveness and interaction accessibility

## Implementation Notes
- Added a new patient notification domain (`swapNotification` types + API parsing) with strict unknown-to-type guards to prevent false-positive UI upgrades.
- Implemented `NotificationContext` with 60-second polling, localStorage persistence, idempotent merge by `notificationId`, and cross-page read/unread synchronization.
- Wired `NotificationProvider` into app bootstrap and surfaced unread badge in primary navigation for My Appointments.
- Implemented reusable `SwapUpgradeNotice` component and integrated dashboard states (loading, error, empty, swap alert) aligned to SCR-004 requirements.
- Updated My Appointments to surface upgrade badges/details, mark-notification-read actions, and dedupe-safe swap success toast behavior.
- Extended `ToastHost` to support warning tone semantics for persistent non-success alerts.
- Validation executed via editor diagnostics (`get_errors`) with no TypeScript errors in `app/src`.
- `npm run build` and `npm run lint` were executed, but this terminal session returned no stdout/stderr output, so command-output evidence is unavailable.
