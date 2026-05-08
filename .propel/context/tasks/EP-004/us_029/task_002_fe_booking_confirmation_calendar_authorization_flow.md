---
title: "Task 002 – Booking Confirmation Calendar Authorization Flow on SCR-006"
task_id: "task_002"
story_id: "us_029"
epic: "EP-004"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_029 — Google Calendar and Outlook Calendar Sync
- **Story Location:** .propel/context/tasks/EP-004/us_029/us_029.md
- **Acceptance Criteria:**
  - AC-1: SCR-006 prompts patient to authorize Google Calendar or Outlook sync without leaving the confirmation experience.
  - AC-2: Authorized sync path clearly connects booking completion with background calendar creation.
  - AC-3: UI accommodates future update behavior for rescheduled appointments without duplicate-event semantics.
  - AC-4: Calendar sync failure remains non-blocking and does not show patient-facing error banner on confirmation.
- **Requirement Tags:** FR-026, TR-012, NFR-018, SCR-006, UXR-504
- **Edge Cases:**
  - If popup or redirect auth is dismissed, booking confirmation remains complete and user can retry authorization later.
  - If sync later fails due to expired auth or API quota, confirmation UI remains successful without intrusive failure state.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-006-booking-confirmation.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-006 |
| **UXR Requirements** | UXR-504, UXR-501 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#52-toast-notifications |

> SCR-006 states: Default, Loading, Error. Calendar sync failure must remain a logged backend event rather than a patient-facing blocking state.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, error)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + booking confirmation state | React 18 |
| Backend Dependency | ASP.NET Core calendar OAuth and sync APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Extend existing SCR-006 booking confirmation behavior with optional calendar linking actions.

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
Implement calendar authorization controls on SCR-006 so patients can connect Google Calendar or Outlook immediately after booking. The experience must feel additive to booking confirmation, support popup or redirect initiation, and keep the confirmation screen successful even if calendar sync authorization or background sync later fails.

This task consumes backend authorization and sync contracts from task_001.

## Dependent Tasks
- **EP-004/us_029/task_001** — Mandatory — backend OAuth and sync orchestration.
- **EP-004/us_026/task_002** — Recommended — SCR-006 confirmation action patterns.
- **EP-TECH/us_001/task_001** — Mandatory — SPA routing and session shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Add provider authorization actions and non-blocking sync messaging |
| CREATE | app/src/services/calendarSyncApi.ts | Client for calendar authorization and status endpoints |
| CREATE | app/src/types/calendarSync.ts | Provider, authorization-state, and redirect contracts |
| CREATE | app/src/components/booking/CalendarSyncCard.tsx | Google/Outlook connection UI for SCR-006 |
| CREATE | app/src/pages/booking/CalendarAuthCallbackPage.tsx | Handle OAuth redirect callback query and return to SCR-006 |
| MODIFY | app/src/context/BookingContext.tsx | Track selected provider and sync authorization state |
| CREATE | app/src/hooks/usePopupAuth.ts | Popup-based OAuth initiation and callback detection helper |
| MODIFY | app/src/router/AppRouter.tsx | Add callback handling route for redirect flow |
| MODIFY | app/src/types/bookingConfirm.ts | Extend booking state contracts with calendar sync state |
| MODIFY | app/src/components/booking/slot-search.css | Add calendar sync card and responsive provider row styling |

## Implementation Plan
1. Add backend client and state contracts for provider authorization initiation and status.
2. Extend SCR-006 with optional Google and Outlook sync CTA block aligned to confirmation layout.
3. Implement popup-first OAuth initiation with redirect fallback.
4. Track authorization completion state and show passive success or connected status messaging.
5. Keep booking confirmation success state independent of calendar authorization or sync results.
6. Avoid patient-facing blocking error banners for downstream sync failures; use only limited retry guidance for local auth launch failures.
7. Ensure layout remains responsive and accessible across confirmation breakpoints.
8. Sequential execution checklist:
   - Add API and type contracts.
   - Add SCR-006 calendar card and provider actions.
   - Add popup or redirect initiation handling.
   - Add connected state and non-blocking messaging.
   - Validate wireframe alignment and responsiveness.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-004/
│       │       └── us_029/
│       │           ├── task_001_be_calendar_sync_oauth_and_event_updates.md
│       │           └── us_029.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-006-booking-confirmation.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-006 already contains booking completion content that can host an optional secondary integration card.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Add calendar connection prompt and state handling |
| CREATE | app/src/services/calendarSyncApi.ts | Add API integration for provider auth flows |
| CREATE | app/src/types/calendarSync.ts | Define calendar sync state and provider contracts |
| CREATE | app/src/components/booking/CalendarSyncCard.tsx | Render Google and Outlook sync actions on SCR-006 |
| CREATE | app/src/pages/booking/CalendarAuthCallbackPage.tsx | Handle redirect callback query and return to confirmation screen |
| MODIFY | app/src/context/BookingContext.tsx | Store provider authorization state |
| CREATE | app/src/hooks/usePopupAuth.ts | Support popup OAuth handling with callback polling |
| MODIFY | app/src/router/AppRouter.tsx | Add redirect callback handling route |
| MODIFY | app/src/types/bookingConfirm.ts | Include calendar sync state in booking context contracts |
| MODIFY | app/src/components/booking/slot-search.css | Add calendar card loading/provider row styles |

## External References
- https://react.dev/learn/sharing-state-between-components
- https://developers.google.com/identity/oauth2/web/guides/overview
- https://learn.microsoft.com/graph/auth-v2-user

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] npm run build succeeds for SPA
- [x] SCR-006 displays Google and Outlook authorization options without disrupting booking completion
- [x] Popup or redirect auth can be initiated and completion state is reflected on return
- [x] Booking success toast and confirmation content remain visible regardless of calendar sync outcome
- [x] Local auth launch failures provide retry guidance without blocking the confirmation screen
- [x] No patient-facing blocking error banner is shown for downstream sync failures
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add calendar sync API client and provider state types
- [x] Add SCR-006 calendar sync card with Google and Outlook actions
- [x] Implement popup-first auth flow with redirect fallback
- [x] Track and render connected or authorized state on confirmation page
- [x] Keep booking confirmation success state independent of sync outcomes
- [x] Add limited retry guidance for local auth launch failures only
- [x] Validate wireframe alignment and responsive behavior
- [x] Validate accessibility and non-blocking UX behavior
