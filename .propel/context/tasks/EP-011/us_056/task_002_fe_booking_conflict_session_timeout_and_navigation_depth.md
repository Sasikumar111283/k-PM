---
title: "Task 002 – Booking Conflict, Session Timeout, and Navigation Depth"
task_id: "task_002"
story_id: "us_056"
epic: "EP-011"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_056 — Form Validation and Booking Conflict Error Handling
- **Story Location:** .propel/context/tasks/EP-011/us_056/us_056.md
- **Acceptance Criteria:**
  - AC-2: SCR-005 shows a non-blocking booking conflict error, refreshes slot availability, and preserves other form values.
  - AC-2 Edge Case: If automatic conflict refresh fails, the user gets a manual refresh action and preserved form data.
  - AC-3: The session timeout warning modal shows a countdown and extend-session path; expiry redirects to login with a session-expired message.
  - AC-4: Primary navigation paths remain within 3 clicks from the dashboard to any feature.
- **Requirement Tags:** UXR-602, UXR-002, UXR-003
- **Edge Cases:**
  - Booking conflict resolution must preserve provider, date, appointment type, and comparable in-progress inputs across automatic or manual refresh attempts.
  - Session expiry must preserve in-progress form state for re-authentication instead of discarding drafts.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-005 |
| **UXR Requirements** | UXR-602, UXR-002, UXR-003 |
| **Design Tokens** | .propel/context/docs/designsystem.md#410-modal, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#53-session-timeout |

> Use SCR-005 and the session-timeout interaction guidance as the baseline for conflict messaging, countdown behavior, and user recovery flow.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router | 6.x |
| State/Data | Existing API query and session state layer | Current repo baseline |
| Styling | Existing SPA styling system / CSS variables | Current repo baseline |
| Design System | Internal modal, alert, and interaction tokens | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Route-level recovery behavior should preserve user input and navigation clarity instead of forcing destructive retries.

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
Implement route-level recovery flows for booking conflicts and session timeout while also enforcing the dashboard-to-feature click-depth constraint. This task handles the user-visible navigation and error-recovery behavior that depends on route state, preserved drafts, and authenticated session transitions.

This task owns SCR-005 conflict recovery, session-timeout warning and expiry handling, and dashboard navigation simplification to keep primary actions within three clicks.

## Dependent Tasks
- **EP-002/us_019/task_001** — Mandatory — booking screen and slot selection baseline for SCR-005.
- **EP-TECH/us_001/task_001** — Mandatory — authentication/session shell and dashboard routing baseline.
- **EP-011/us_056/task_001** — Recommended — shared form validation foundations support preserved field-state rendering.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/features/patient/booking/**/*.tsx | Add SCR-005 conflict messaging, slot refresh, and form-state preservation |
| MODIFY | app/src/hooks/**/*.ts | Persist in-progress form state across conflict recovery and session timeout |
| MODIFY | app/src/components/common/Modal*.tsx | Support countdown timer and extend-session actions for timeout warning |
| MODIFY | app/src/app/routing/**/* | Add session-expired redirect messaging and simplify primary navigation depth |
| MODIFY | app/src/features/**/dashboard*.tsx | Keep feature entry points reachable within three clicks from each dashboard |

## Implementation Plan
1. Add SCR-005 booking conflict handling that surfaces a non-blocking inline error and refreshes availability.
2. Preserve non-conflicted form inputs through automatic and manual slot refresh flows.
3. Add session-timeout warning modal countdown and extend-session action on authenticated screens.
4. Redirect expired sessions to login with a session-expired message while preserving draft state for re-entry.
5. Audit dashboard navigation paths and reduce any path exceeding three clicks.
6. Validate booking recovery, timeout flow, and click-depth behavior on representative role journeys.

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
│       │       └── us_056/
│       │           ├── us_056.md
│       │           └── task_001_fe_shared_form_validation_and_field_error_mapping.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-005-slot-search.html
├── app/
│   └── src/
│       ├── app/
│       ├── components/
│       ├── features/
│       └── hooks/
└── README.md
```

> us_056 needs route-level recovery behavior that fixes destructive retries and overly deep navigation paths.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/features/patient/booking/**/*.tsx | Implement conflict recovery, refreshed availability, and preserved form values on SCR-005 |
| MODIFY | app/src/hooks/**/*.ts | Persist and restore draft form state across conflict and timeout flows |
| MODIFY | app/src/components/common/Modal*.tsx | Add timeout countdown and extend-session interaction support |
| MODIFY | app/src/app/routing/**/* | Add session-expired redirect messaging and reduce feature path depth |
| MODIFY | app/src/features/**/dashboard*.tsx | Expose primary feature navigation within three clicks from role dashboards |

## External References
- https://reactrouter.com/en/main/start/overview
- https://developer.mozilla.org/en-US/docs/Web/API/Window/sessionStorage
- https://developer.mozilla.org/en-US/docs/Web/Accessibility/ARIA/Roles/dialog_role

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [x] `npm run build` succeeds after route and session behavior changes.
- [x] SCR-005 conflict handling preserves other form values while refreshing slot availability.
- [x] Conflict refresh failure exposes a manual refresh path without losing form data.
- [x] Session timeout warning shows countdown and extend-session behavior on authenticated screens.
- [x] Expired sessions redirect to login with a session-expired message and preserved draft state.
- [x] Representative feature journeys remain within three clicks from each dashboard.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [x] Implement SCR-005 non-blocking conflict error and availability refresh
- [x] Preserve booking form state through automatic and manual refresh recovery
- [x] Add countdown-based session-timeout warning modal behavior
- [x] Add session-expired redirect messaging with draft-state preservation
- [x] Reduce dashboard-to-feature navigation depth to three clicks or fewer
- [ ] Validate booking recovery, timeout, and dashboard navigation journeys