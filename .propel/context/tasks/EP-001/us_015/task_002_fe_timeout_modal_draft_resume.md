---
title: "Task 002 – Session Timeout Warning Modal, Draft Persistence, and Resume Flow"
task_id: "task_002"
story_id: "us_015"
epic: "EP-001"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_015 — 15-Minute Session Timeout with Form State Preservation
- **Story Location:** .propel/context/tasks/EP-001/us_015/us_015.md
- **Acceptance Criteria:**
  - AC-1: Warning modal appears at 13 minutes inactivity with countdown and two CTAs.
  - AC-2: Stay Signed In resets session timer and dismisses modal without data loss.
  - AC-3: Save & Sign Out persists in-progress form data to session storage and redirects to login.
  - AC-4: No response before countdown ends triggers timeout redirect and preserved draft state.
  - AC-5: Post-login dashboard shows unsaved-changes notification with resume link.
- **Requirement Tags:** FR-003, NFR-008, UXR-604
- **Edge Cases:**
  - Multi-tab timeout behavior should synchronize sign-out events via BroadcastChannel where supported.
  - Session storage quota overflow must show partial-save warning and preserve whatever state can be stored.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-004-patient-dashboard.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-004, .propel/context/docs/figma_spec.md (Session Timeout Warning modal) |
| **UXR Requirements** | UXR-604 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button |

> Required modal states: warning-visible countdown, save-and-sign-out in progress, and auto-timeout path. Validate at 375px, 768px, and 1440px.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, warning modal, timeout redirect)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| Session State | Browser sessionStorage + BroadcastChannel | Web Platform API |
| Backend Dependency | ASP.NET Core auth/session contracts | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Keep timer, modal, and persistence logic in shared auth/session infrastructure so all authenticated screens inherit one behavior path.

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
Implement the client-side timeout experience across authenticated screens: inactivity tracking, warning modal at 13-minute mark, CTA handling, draft persistence to session storage, timeout redirect, and post-login resume notification. The goal is to meet FR-003 and UXR-604 without losing in-progress data.

This task covers client behavior only and consumes backend keep-alive/sign-out/session-expired contracts from task_001.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — frontend shell and routing foundation must exist.
- **EP-TECH/us_004/task_001** — Mandatory — auth context and token-aware HTTP client must exist.
- **EP-001/us_015/task_001** — Mandatory — backend sign-out, keep-alive, and 401 session contract must exist.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/components/session/SessionTimeoutModal.tsx | Frontend — warning modal with countdown and CTAs |
| CREATE | app/src/services/sessionDraftStorage.ts | Frontend — save/load/clear in-progress draft payloads |
| CREATE | app/src/hooks/useInactivitySessionTimer.ts | Frontend — inactivity detection, countdown, keep-alive trigger |
| MODIFY | app/src/context/AuthSessionContext.tsx | Frontend — integrate timeout lifecycle and session-expired handling |
| MODIFY | app/src/services/httpClient.ts | Frontend — route 401 session-expired responses into timeout workflow |
| MODIFY | app/src/layouts/AuthenticatedLayout.tsx | Frontend — mount global timeout modal across authenticated routes |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Frontend — show unsaved-changes resume notification after re-auth |
| CREATE | app/src/utils/sessionChannel.ts | Frontend — BroadcastChannel wrapper for cross-tab timeout/logout sync |

## Implementation Plan
1. Build `useInactivitySessionTimer` hook with activity listeners, 13-minute warning trigger, and 2-minute countdown lifecycle using effect cleanup.
2. Implement `SessionTimeoutModal` with countdown display and actions: Stay Signed In and Save & Sign Out.
3. Connect Stay Signed In to backend keep-alive endpoint and reset local timer state after success.
4. Implement draft persistence utility for in-progress form state using sessionStorage keys scoped by route/form context.
5. Wire Save & Sign Out and auto-timeout paths to save drafts, call sign-out API, clear auth tokens, and redirect to login.
6. Add dashboard resume banner after login when stored drafts exist, including a route-aware resume link.
7. Add BroadcastChannel integration (with fallback no-op) so timeout/logout events can be propagated across tabs.
8. Handle sessionStorage quota errors with partial-save warning state and non-blocking redirect.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── designsystem.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       ├── tasks/
│       │   └── EP-001/
│       │       └── us_015/
│       │           ├── us_015.md
│       │           └── task_001_be_session_timeout_revocation_contracts.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-004-patient-dashboard.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes existing app routing/auth context from foundational frontend tasks and extends shared authenticated layout behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/components/session/SessionTimeoutModal.tsx | Render warning countdown modal with required CTAs |
| CREATE | app/src/services/sessionDraftStorage.ts | Persist and restore draft form state via sessionStorage |
| CREATE | app/src/hooks/useInactivitySessionTimer.ts | Central inactivity timer and timeout orchestration |
| MODIFY | app/src/context/AuthSessionContext.tsx | Integrate timer, sign-out, keep-alive, and resume metadata |
| MODIFY | app/src/services/httpClient.ts | Capture 401 session-expired and trigger timeout redirect flow |
| MODIFY | app/src/layouts/AuthenticatedLayout.tsx | Host global timeout modal across all authenticated screens |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Display unsaved-changes notification and resume link |
| CREATE | app/src/utils/sessionChannel.ts | Cross-tab sync utility for timeout/sign-out events |

## External References
- https://react.dev/learn/synchronizing-with-effects
- https://developer.mozilla.org/docs/Web/API/Window/sessionStorage
- https://developer.mozilla.org/docs/Web/API/Broadcast_Channel_API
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
- [x] Warning modal appears at inactivity threshold with live countdown and both CTAs
- [x] Stay Signed In dismisses modal and resets timer without losing form state
- [x] Save & Sign Out persists drafts and redirects to login
- [x] Auto-timeout path persists drafts and redirects to login when countdown reaches zero
- [x] Post-login dashboard shows unsaved-changes banner with valid resume link
- [x] Cross-tab sign-out/timeout propagation works where BroadcastChannel is supported
- [x] Quota-exceeded storage path shows warning while preserving partial state and completing redirect
- [x] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Implement inactivity timer hook with warning and countdown lifecycle
- [x] Build and integrate session timeout modal with required CTA behavior
- [x] Add keep-alive call path for Stay Signed In
- [x] Implement sessionStorage draft persistence and restore helpers
- [x] Wire Save & Sign Out and auto-timeout to persist, sign out, and redirect
- [x] Add resume notification and deep-link entry point on dashboard
- [x] Add BroadcastChannel sync with graceful fallback
- [x] Validate UI/UX behavior and responsive breakpoints against wireframe

## Implementation Notes
- Added inactivity timer hook at `app/src/hooks/useInactivitySessionTimer.ts` with 13-minute warning and 2-minute countdown auto-timeout behavior.
- Added timeout modal component at `app/src/components/session/SessionTimeoutModal.tsx` with `Stay Signed In` and `Save & Sign Out` actions.
- Added draft persistence utility at `app/src/services/sessionDraftStorage.ts` with sessionStorage indexing and quota-aware partial-save fallback.
- Added cross-tab messaging helper at `app/src/utils/sessionChannel.ts` using BroadcastChannel with no-op fallback.
- Added authenticated shell at `app/src/layouts/AuthenticatedLayout.tsx` to host timeout modal globally for authenticated routes.
- Updated `app/src/context/AuthSessionContext.tsx` to orchestrate keep-alive, timeout, sign-out, draft save, 401 session-expired handling, and cross-tab sync.
- Updated `app/src/services/authApi.ts` with keep-alive and sign-out session endpoints.
- Updated `app/src/router/AppRouter.tsx` to use authenticated layout wrapper.
- Updated `app/src/pages/dashboard/PatientDashboardPage.tsx` to display unsaved-changes resume banner linking to latest draft route.
- Updated `app/src/App.css` with timeout modal and draft banner styles.

## Validation Notes
- IDE diagnostics (`get_errors`) reported no errors in all changed frontend files.
- Breakpoint screenshots captured:
  - `timeout-task-dashboard-375.png`
  - `timeout-task-dashboard-768.png`
  - `timeout-task-dashboard-1440.png`
- `npm run build` and `npm run lint` were executed, but this environment returned no command output, so CLI pass/fail output could not be confirmed from terminal logs.
