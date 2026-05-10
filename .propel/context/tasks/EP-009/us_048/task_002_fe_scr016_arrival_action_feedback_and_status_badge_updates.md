---
title: "Task 002 – SCR-016 Arrival Action Feedback and Status Badge Updates"
task_id: "task_002"
story_id: "us_048"
epic: "EP-009"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_048 — Staff-Only Arrival Marking and Check-In Recording
- **Story Location:** .propel/context/tasks/EP-009/us_048/us_048.md
- **Acceptance Criteria:**
  - AC-1: Staff can trigger "Mark as Arrived" from SCR-016 or SCR-015 and see immediate UI status refresh.
  - AC-3: Non-Staff access attempts to arrival action path are blocked via role-aware UX handling.
  - AC-4: Late arrivals can still be marked arrived with optional note input support.
- **Requirement Tags:** FR-032, FR-033, UC-009, UXR-402, UXR-504, UXR-205
- **Edge Cases:**
  - Re-marking an already arrived appointment should surface safe no-op feedback without duplicate success spam.
  - Arrival flow must support demographic-only walk-in records without requiring patient-account UI assumptions.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-016-appointment-detail.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-016, .propel/context/docs/figma_spec.md#SCR-015 |
| **UXR Requirements** | UXR-402, UXR-504, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md#47-appointment-card, .propel/context/docs/designsystem.md#52-toast-notifications, .propel/context/docs/designsystem.md#46-risk-badge-uxr-205-uxr-402 |

> Keep existing status-chip visual language and add arrived-state transition behavior with clear feedback.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, arrived, check-in confirm, error)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + staff appointment/queue context | React 18 |
| Backend Dependency | ASP.NET Core arrival transition endpoint | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first staff workflows) | 320px+ |

> Status badges and arrival feedback must use color plus text/icon semantics.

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
Implement Staff-facing arrival action UI behavior across appointment detail and queue views so check-in status updates are immediate, role-safe, and clearly communicated. The flow must support optional late-arrival note input, preserve existing appointment-status visual semantics, and avoid duplicate success signals for idempotent re-mark attempts.

This task owns arrived action controls, status badge updates, toast/error behavior, and role-aware action gating in SCR-016 and queue-triggered surfaces.

## Dependent Tasks
- **EP-009/us_048/task_001** — Mandatory — requires arrival endpoint contract, idempotency behavior, and audit-backed mutation.
- **EP-009/us_047/task_002** — Recommended — reuses queue screen interaction patterns.
- **EP-TECH/us_004/task_001** — Mandatory — requires role context and Staff-only route/action permissions.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/AppointmentDetailPage.tsx | Add mark-arrived action wiring, late-note input, and arrived-state refresh |
| MODIFY | app/src/pages/staff/SameDayQueuePage.tsx | Add queue-origin mark-arrived trigger and result propagation |
| MODIFY | app/src/components/queue/KeyboardReorderListbox.tsx | Add queue-row status badge and arrived action entry point |
| CREATE | app/src/components/appointments/MarkArrivedAction.tsx | Reusable arrived-action control with loading/idempotent feedback states |
| CREATE | app/src/components/appointments/LateArrivalNoteModal.tsx | Optional note capture UI before arrived submission |
| CREATE | app/src/components/appointments/AppointmentStatusBadge.tsx | Reusable arrived/confirmed status badge with icon + text semantics |
| CREATE | app/src/services/staffAppointmentsApi.ts | Add staff appointment detail + arrive mutation integration |
| CREATE | app/src/types/staffAppointments.ts | Add staff appointment detail and arrived mutation contracts |
| MODIFY | app/src/services/staffQueueApi.ts | Seed queue items with frontend status fields for arrival updates |
| MODIFY | app/src/types/staffQueue.ts | Add queue item status and arrival metadata fields |
| MODIFY | app/src/context/StaffQueueContext.tsx | Sync queue item status changes after arrival action |
| CREATE | app/src/pages/staff/appointment-detail.css | Add SCR-016 arrival-specific layout adjustments |

## Implementation Plan
1. Add mark-arrived action trigger to SCR-016 and queue-origin appointment rows.
2. Integrate arrival mutation API with optimistic-safe UI refresh on success.
3. Add optional late-arrival note modal path before final submission.
4. Update status badge rendering to arrived visuals with color + icon + text semantics.
5. Handle non-Staff or forbidden action responses with blocked-action UX messaging.
6. Add idempotent-response handling to avoid duplicate success toasts for re-mark attempts.
7. Ensure demographic-only walk-in rows display arrived status without account-dependent rendering assumptions.
8. Keep error banners persistent and success toasts auto-dismiss per UXR-504.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   └── EP-009/
│       │       ├── us_046/
│       │       │   ├── task_001_be_staff_walkin_booking_rbac_and_optional_account_transaction_flow.md
│       │       │   └── task_002_fe_scr014_walkin_booking_form_link_or_create_and_access_feedback.md
│       │       ├── us_047/
│       │       │   ├── task_001_be_same_day_queue_reorder_remove_rules_and_audit_events.md
│       │       │   └── task_002_fe_scr015_keyboard_queue_reordering_and_confirm_remove_accessibility.md
│       │       └── us_048/
│       │           ├── us_048.md
│       │           └── task_001_be_staff_arrival_transition_rbac_idempotency_and_audit.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-016-appointment-detail.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Scope is focused on arrived-action behavior and status communication for staff workflows.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/AppointmentDetailPage.tsx | Add arrival action and arrived-state refresh logic |
| MODIFY | app/src/pages/staff/SameDayQueuePage.tsx | Add queue-origin arrived action behavior |
| MODIFY | app/src/components/queue/KeyboardReorderListbox.tsx | Add queue-row arrived action and status feedback |
| CREATE | app/src/components/appointments/MarkArrivedAction.tsx | Add reusable arrived-action component |
| CREATE | app/src/components/appointments/LateArrivalNoteModal.tsx | Add optional late-note input modal |
| CREATE | app/src/components/appointments/AppointmentStatusBadge.tsx | Add reusable status badge for confirmed and arrived states |
| CREATE | app/src/services/staffAppointmentsApi.ts | Add arrive transition API call |
| CREATE | app/src/types/staffAppointments.ts | Add arrived response and idempotent flag types |
| MODIFY | app/src/services/staffQueueApi.ts | Add frontend queue status defaults |
| MODIFY | app/src/types/staffQueue.ts | Add queue status metadata required by arrival UX |
| MODIFY | app/src/context/StaffQueueContext.tsx | Sync queue state after arrival mutation |
| CREATE | app/src/pages/staff/appointment-detail.css | Add SCR-016 badge/action layout styling |

## External References
- https://react.dev/learn/responding-to-events
- https://react.dev/learn/updating-objects-in-state
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [x] Staff can mark appointment as arrived from SCR-016 and see immediate status update.
- [x] Queue-origin arrival action updates queue and appointment status consistently.
- [x] Patient/non-Staff arrival attempts display blocked-action UX path.
- [x] Optional late-arrival note path submits and persists note metadata.
- [x] Status badge shows arrived state with color + icon + text semantics.
- [x] Re-marking arrived appointment returns no-op feedback without duplicate success spam.
- [x] Success and error feedback follows UXR-504 behavior.
- [ ] Visual comparison completed at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

> `npm run build` is currently blocked by unrelated pre-existing TypeScript errors outside the arrival UI slice (AI ops banner, Patient360 context, StaffDashboard context, Intake pages, auth page, and hooks). `/analyze-ux` is not available in this workspace shell. Breakpoint screenshot validation was not run because the app is not in a clean buildable state.

## Implementation Checklist
- [x] Add mark-arrived controls on appointment detail and queue surfaces
- [x] Integrate arrival mutation API call and UI state refresh
- [x] Implement optional late-arrival note modal flow
- [x] Update arrived status badge rendering semantics
- [x] Add forbidden-action UX handling for non-Staff responses
- [x] Add idempotent no-op feedback handling for repeated arrival actions
- [x] Sync queue and appointment contexts after arrival updates
- [x] Align arrival success/error feedback with UXR-504
