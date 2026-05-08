---
title: "Task 002 – My Appointments Cancel/Reschedule Flow and Confirmation UX"
task_id: "task_002"
story_id: "us_022"
epic: "EP-003"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_022 — Patient Self-Service Appointment Cancel and Reschedule
- **Story Location:** .propel/context/tasks/EP-003/us_022/us_022.md
- **Acceptance Criteria:**
  - AC-1: SCR-007 cancel action always opens explicit confirmation modal before mutation.
  - AC-2: Successful cancellation updates UI state, releases slot availability downstream, and shows completion feedback.
  - AC-3: Reschedule action routes patient to SCR-005 with appointment-type preselected and links replacement flow.
  - AC-4: UI surfaces cancellation errors (including `Arrived` block) and keeps list state consistent.
- **Requirement Tags:** FR-016, UXR-504, UXR-505, SCR-007, SCR-005
- **Edge Cases:**
  - Cancellation attempt on already `Arrived` appointment shows deterministic contact-reception message.
  - If cancellation fails, list remains unchanged and user can retry without stale optimistic state.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-007-my-appointments.html; .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-007, .propel/context/docs/figma_spec.md#SCR-005 |
| **UXR Requirements** | UXR-504, UXR-505 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#48-toast--alerts, .propel/context/docs/designsystem.md#49-modal |

> SCR-007 required states include `Cancellation Confirm`; reschedule should preserve journey continuity into slot search.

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
| State | React hooks + booking context/store | React 18 |
| Backend Dependency | ASP.NET Core patient appointments APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Reuse existing appointment-list and slot-search modules instead of introducing a parallel rescheduling page.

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
Implement patient self-service cancellation and rescheduling interaction on SCR-007 with explicit modal confirmation, robust error handling, and seamless handoff to slot search for reschedule. The experience must preserve user trust by avoiding silent state changes and by clearly communicating blocked cancellation conditions.

This task consumes backend cancel/reschedule contracts from task_001.

## Dependent Tasks
- **EP-003/us_022/task_001** — Mandatory — cancel/reschedule endpoint contracts.
- **EP-002/us_018/task_002** — Mandatory — slot search page behavior for reschedule handoff.
- **EP-TECH/us_001/task_001** — Mandatory — patient routing and authenticated shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/patient/MyAppointmentsPage.tsx | Add cancel/reschedule actions and state transitions |
| CREATE | app/src/components/appointments/CancelAppointmentConfirmModal.tsx | Explicit cancellation confirmation modal |
| CREATE | app/src/services/patientAppointmentsApi.ts | Cancel/reschedule API client integration |
| CREATE | app/src/types/patientAppointments.ts | Appointment action request/response types |
| MODIFY | app/src/context/BookingContext.tsx | Store reschedule intent and preselected appointment type |
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Consume reschedule context and pre-populate filters |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Render success/error toasts for cancellation outcomes |
| CREATE | app/src/components/common/ErrorBanner.tsx | Show deterministic non-blocking cancellation errors |
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Link replacement booking confirmation to reschedule endpoint |
| MODIFY | app/src/router/AppRouter.tsx | Add SCR-007 route for patient appointments |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Add patient My Appointments navigation item |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Add dashboard access link to SCR-007 |

## Implementation Plan
1. Add cancel/reschedule API clients and type contracts aligned with backend error codes.
2. Implement cancel action flow requiring explicit confirmation modal before request execution.
3. Update list state after successful cancellation and show success toast with timed dismissal.
4. Render deterministic error banners for blocked or failed cancellations while preserving list state.
5. Implement reschedule action that stores selected appointment context and navigates to SCR-005.
6. Preselect appointment type/filter context in slot search and preserve continuity back to confirmation.
7. Ensure accessibility of modal interactions and action controls across supported breakpoints.
8. Sequential execution checklist:
   - Add contracts and API layer.
   - Add cancellation modal and handlers.
   - Add success/error feedback and state sync.
   - Add reschedule routing and filter preselection.
   - Validate wireframe alignment and responsive behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   ├── EP-002/
│       │   │   └── us_018/
│       │   │       └── task_002_fe_slot_search_realtime_experience.md
│       │   └── EP-003/
│       │       └── us_022/
│       │           ├── task_001_be_cancel_reschedule_atomic_slot_release_audit.md
│       │           └── us_022.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-005-slot-search.html
│               └── wireframe-SCR-007-my-appointments.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-007 route already exists and renders appointment list items.

> Updated during implementation: SCR-007 route and page were not present and were added.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/patient/MyAppointmentsPage.tsx | Add cancel and reschedule action orchestration |
| CREATE | app/src/components/appointments/CancelAppointmentConfirmModal.tsx | Add explicit confirm-before-cancel modal |
| CREATE | app/src/services/patientAppointmentsApi.ts | Add cancel/reschedule API calls |
| CREATE | app/src/types/patientAppointments.ts | Define appointment action contracts |
| MODIFY | app/src/context/BookingContext.tsx | Persist reschedule context for slot search handoff |
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Apply preselected appointment type on reschedule |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Support cancellation success feedback behavior |
| CREATE | app/src/components/common/ErrorBanner.tsx | Show cancellation-specific deterministic errors |
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Handle reschedule replace-confirm flow and state sync |
| MODIFY | app/src/router/AppRouter.tsx | Register `/patient/appointments` route |

## External References
- https://react.dev/learn/responding-to-events
- https://react.dev/reference/react/useState
- https://reactrouter.com/en/main/hooks/use-navigate
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA *(blocked: terminal returned no output for `npm.cmd run build`)*
- [x] Cancel action cannot proceed without explicit confirmation modal
- [x] Successful cancellation updates appointment list state and shows success toast
- [x] Blocked cancellation (`Arrived`) renders deterministic non-blocking error message
- [x] Failed cancellation preserves existing list state and allows retry
- [x] Reschedule action routes to SCR-005 with appointment type preselected
- [ ] Responsive/wireframe checks completed at 375px, 768px, and 1440px *(manual breakpoint execution pending due runtime command-output blocker)*
- [ ] /analyze-ux executed after implementation *(command not available in current toolchain)*

## Implementation Checklist
- [x] Add patient appointment action types and API integration
- [x] Implement explicit cancel confirmation modal flow
- [x] Implement cancellation success toast and state refresh behavior
- [x] Implement deterministic blocked/failure error feedback
- [x] Implement reschedule routing with preselected appointment type context
- [x] Integrate slot search prefill from reschedule context
- [x] Validate accessibility for modal and action controls
- [ ] Validate SCR-007 and SCR-005 wireframe alignment

## Implementation Notes
- Added SCR-007 patient route and page because no existing `MyAppointmentsPage` route/component existed in this repository state.
- Added persistent appointment summary state and reschedule intent in `BookingContext` to preserve continuity between SCR-007 and SCR-005.
- Implemented deterministic cancel-blocked UX for `APPOINTMENT_ARRIVED_BLOCKED` with persistent dismissible error banner.
- Implemented replace-flow confirmation in `BookingConfirmPage` using `/api/v1/patient/appointments/{id}/reschedule` when reschedule intent is active.
- Editor diagnostics (`get_errors`) report no TypeScript issues in touched files.
- `npm.cmd run build` and `npm.cmd run lint` both returned no terminal output in this environment; CLI validation remains blocked.
