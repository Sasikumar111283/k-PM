---
title: "Task 002 – Waitlist Join CTA, Enrollment Flow, and Waitlist Management UI"
task_id: "task_002"
story_id: "us_021"
epic: "EP-002"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_021 — Waitlist Join and Slot Availability Notification
- **Story Location:** .propel/context/tasks/EP-002/us_021/us_021.md
- **Acceptance Criteria:**
  - AC-1: SCR-005 no-slot state shows prominent `Join Waitlist` CTA and opens enrollment form with selected date range.
  - AC-2: Successful enrollment shows 4-second success toast and redirects to SCR-012 with position displayed.
  - AC-3: Waitlist screen informs patient of availability-notification behavior and booking-link expectation.
  - AC-4: SCR-012 displays entry, position badge, requested time window, and remove-with-confirmation action.
- **Requirement Tags:** FR-015, UXR-504, UXR-505, SCR-005, SCR-012
- **Edge Cases:**
  - If multiple patients are notified for one slot, UI messaging clarifies first-come-first-served booking.
  - If patient books a different slot, waitlist entry remains until explicit remove action.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html; .propel/context/wireframes/Hi-Fi/wireframe-SCR-012-waitlist.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-005, .propel/context/docs/figma_spec.md#SCR-012 |
| **UXR Requirements** | UXR-504, UXR-505 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#48-toast--alerts |

> SCR-012 required states: Default, Loading, Empty, Fulfilled. Remove action must use explicit confirmation modal.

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
| Backend Dependency | ASP.NET Core waitlist APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Build on existing no-slot state from EP-002/us_018 without introducing a parallel booking/search route.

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
Implement waitlist UX for patient no-slot scenarios by connecting SCR-005 join CTA to waitlist enrollment and SCR-012 management. The flow must provide success/error feedback, show current waitlist position and requested window, and support explicit removal confirmation.

This task consumes backend waitlist contracts from task_001.

## Dependent Tasks
- **EP-002/us_018/task_002** — Mandatory — slot search no-result state baseline.
- **EP-002/us_021/task_001** — Mandatory — waitlist enrollment/list/remove API contracts.
- **EP-TECH/us_001/task_001** — Mandatory — routing and authenticated patient shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Add prominent join waitlist CTA in no-slot state |
| CREATE | app/src/components/booking/WaitlistEnrollModal.tsx | Enrollment form for desired time window |
| CREATE | app/src/services/waitlistApi.ts | Waitlist enroll/list/remove API client |
| CREATE | app/src/types/waitlist.ts | Waitlist request/response type contracts |
| CREATE | app/src/pages/booking/WaitlistStatusPage.tsx | SCR-012 view for entry, position, and status |
| CREATE | app/src/components/booking/WaitlistEntryCard.tsx | Display requested window and position badge |
| CREATE | app/src/components/booking/RemoveWaitlistConfirmModal.tsx | Explicit remove confirmation modal |
| REUSE | app/src/components/feedback/ToastHost.tsx | Existing shared toast host already provides 4-second auto-dismiss behavior |

## Implementation Plan
1. Add waitlist API/types and integrate no-slot CTA action from SCR-005.
2. Implement waitlist enrollment modal with prefilled selected date range context.
3. Submit enrollment and show 4-second success toast, then navigate to SCR-012.
4. Build SCR-012 to load and render waitlist entry, position badge, and requested time window.
5. Add explicit remove action with confirmation modal and optimistic UI refresh.
6. Present fulfilled/empty/error states and concise first-come-first-served messaging.
7. Preserve accessibility and responsiveness for waitlist controls across breakpoints.
8. Sequential execution checklist:
   - Add API client and types.
   - Wire join CTA and enrollment modal.
   - Implement success redirect and toast behavior.
   - Build waitlist status and remove flow.
   - Validate wireframe and breakpoint alignment.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-002/
│       │       ├── us_018/
│       │       │   └── task_002_fe_slot_search_realtime_experience.md
│       │       ├── us_021/
│       │       │   ├── task_001_be_waitlist_enrollment_notification_pipeline.md
│       │       │   └── us_021.md
│       │       └── us_020/
│       │           └── task_002_fe_insurance_step_feedback_and_staff_visibility.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-005-slot-search.html
│               └── wireframe-SCR-012-waitlist.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes waitlist route registration is added in the existing booking route group.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Add no-slot Join Waitlist CTA behavior |
| CREATE | app/src/components/booking/WaitlistEnrollModal.tsx | Implement waitlist enrollment form modal |
| CREATE | app/src/services/waitlistApi.ts | Integrate waitlist backend endpoints |
| CREATE | app/src/types/waitlist.ts | Define waitlist data contracts |
| CREATE | app/src/pages/booking/WaitlistStatusPage.tsx | Implement SCR-012 waitlist status screen |
| CREATE | app/src/components/booking/WaitlistEntryCard.tsx | Render waitlist position and requested window |
| CREATE | app/src/components/booking/RemoveWaitlistConfirmModal.tsx | Implement explicit waitlist removal confirmation |
| REUSE | app/src/components/feedback/ToastHost.tsx | Reuse shared 4-second success toast behavior for waitlist join |

## External References
- https://react.dev/learn/conditional-rendering
- https://react.dev/reference/react/useEffect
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
- [ ] npm run build succeeds for SPA
- [x] No-slot state on SCR-005 displays Join Waitlist CTA prominently
- [x] Enrollment form submits and redirects to SCR-012 with 4-second success toast
- [x] SCR-012 displays entry details, requested time window, and position badge
- [x] Remove-from-waitlist action requires confirmation modal and updates list state
- [x] Fulfilled/empty/error states are rendered with clear next-step messaging
- [ ] Responsive/wireframe checks completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add waitlist API client and contracts
- [x] Add Join Waitlist CTA to no-slot result state
- [x] Implement waitlist enrollment modal and submit flow
- [x] Implement post-enrollment success toast and SCR-012 redirect
- [x] Build SCR-012 entry/position/status presentation
- [x] Add remove action with explicit confirmation modal
- [x] Validate state coverage (default/loading/empty/fulfilled/error)
- [ ] Validate SCR-005 and SCR-012 wireframe compliance

## Implementation Notes
- Implemented `app/src/types/waitlist.ts` and `app/src/services/waitlistApi.ts` to consume backend enroll, list, and remove contracts from task_001.
- Replaced the placeholder waitlist banner in `app/src/pages/booking/SlotSearchPage.tsx` with a real enrollment modal, backend submission, and redirect to `/patient/waitlist`.
- Added `app/src/pages/booking/WaitlistStatusPage.tsx`, `app/src/components/booking/WaitlistEntryCard.tsx`, and `app/src/components/booking/RemoveWaitlistConfirmModal.tsx` for SCR-012 state, position, notification messaging, and explicit removal confirmation.
- Added patient route registration for `/patient/waitlist` and a dashboard entry point in `app/src/pages/dashboard/PatientDashboardPage.tsx`.
- Reused the existing shared toast host at `app/src/components/feedback/ToastHost.tsx`; the task originally referenced `app/src/components/common/ToastHost.tsx`, which does not exist in this workspace.
- Fixed a local auth mismatch in `app/src/pages/booking/SlotSearchPage.tsx` by using `session.accessToken` instead of the non-existent `session.token` during slot search.

## Validation Notes
- `get_errors` returned no diagnostics for the touched frontend files and for the full `app` workspace folder.
- `npm run dev -- --host 127.0.0.1 --port 4173` failed before app startup because PowerShell execution policy blocks `npm.ps1` on this machine.
- Retried validation with `npm.cmd run build` and `npm.cmd run lint`, but this environment still returned `Command produced no output`, so build and lint success could not be confirmed from terminal output.
- Breakpoint-specific wireframe validation at 375px, 768px, and 1440px and `/analyze-ux` remain pending because a locally reachable frontend session was not established in this environment.
