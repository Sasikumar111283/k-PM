---
title: "Task 002 – Booking Flow UI, Conflict Recovery, and Confirmation Experience"
task_id: "task_002"
story_id: "us_019"
epic: "EP-002"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_019 — Appointment Booking with Preferred Slot Designation
- **Story Location:** .propel/context/tasks/EP-002/us_019/us_019.md
- **Acceptance Criteria:**
  - AC-1: Booking flow completes in <=5 steps and shows SCR-006 confirmation after successful submit.
  - AC-2: Concurrent booking conflict shows non-blocking "Slot just taken" message, reloads calendar, and preserves name/insurance entries.
  - AC-3: Preferred unavailable slot selection is optional and acknowledged on confirmation.
  - AC-4: UI sends booking payload that supports atomic slot transition and linked appointment creation.
  - AC-5: Confirmation view reflects post-booking status, including risk processing state once available.
- **Requirement Tags:** FR-010, FR-011, UC-002, UXR-101, UXR-501, UXR-504, UXR-602
- **Edge Cases:**
  - If network interruption occurs during submit, restore step state and retain entered values for retry.
  - If preferred slot is not selected, confirmation still renders success without preference metadata.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html; .propel/context/wireframes/Hi-Fi/wireframe-SCR-006-booking-confirmation.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-005, .propel/context/docs/figma_spec.md#SCR-006 |
| **UXR Requirements** | UXR-101, UXR-501, UXR-504, UXR-602 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#42-textfield, .propel/context/docs/designsystem.md#48-toast--alerts |

> SCR-006 required states: Default, Loading, Error. SCR-005 conflict state must preserve non-slot form fields.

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
| Backend Dependency | ASP.NET Core booking APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Extend existing booking journey introduced in EP-002/us_018 instead of introducing an alternate flow.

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
Implement the patient booking continuation from SCR-005 through SCR-006 with deterministic submission, conflict recovery, and confirmation acknowledgment for preferred-slot selection. The UI must maintain <=5-step usability, preserve in-progress form values across conflict and retry scenarios, and surface success/error states using existing design-system alert patterns.

This task consumes backend contracts from task_001 for confirmation, conflict handling, and no-show risk status hydration.

## Dependent Tasks
- **EP-002/us_018/task_002** — Mandatory — slot search and selection UI baseline.
- **EP-002/us_019/task_001** — Mandatory — booking confirm API and conflict response contract.
- **EP-TECH/us_001/task_001** — Mandatory — SPA shell/routing and shared auth scaffolding.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Keep selection state and route transition into confirm step |
| CREATE | app/src/pages/booking/BookingConfirmPage.tsx | Submit booking, show confirmation, and display preferred slot acknowledgment |
| CREATE | app/src/components/booking/PreferredSlotSelector.tsx | Optional unavailable slot picker for preference designation |
| CREATE | app/src/components/booking/BookingConflictBanner.tsx | Non-blocking conflict message with refresh action |
| CREATE | app/src/services/bookingApi.ts | Confirm booking API client and conflict mapping |
| CREATE | app/src/types/bookingConfirm.ts | Request/response types for booking confirmation |
| MODIFY | app/src/context/BookingContext.tsx | Preserve name/insurance/selected-slot state across conflict refreshes |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Align success toast lifecycle and error persistence behavior |
| MODIFY | app/src/components/booking/SlotResultsGrid.tsx | Add deterministic slot selection and selected state |
| MODIFY | app/src/router/AppRouter.tsx | Add booking confirmation route |

## Implementation Plan
1. Extend booking state model to carry selected slot, insurance data, and optional preferred slot ID through confirm step.
2. Build preferred slot selector component that allows optional unavailable slot choice without blocking submission.
3. Integrate confirm-booking API client and render loading state within 200ms of submit.
4. Handle conflict responses by showing non-blocking banner, refreshing slot calendar, and preserving non-slot form data.
5. Route successful responses to SCR-006 confirmation with appointment details and preferred-slot acknowledgment copy.
6. Surface success toast behavior and persistent dismissible error banners per interaction requirements.
7. Hydrate and display no-show risk processing/result indicators when backend status becomes available.
8. Sequential execution checklist:
   - Add contracts and API client.
   - Implement preferred slot selector and confirm submit flow.
   - Implement conflict recovery behavior with state preservation.
   - Implement SCR-006 confirmation content and toast/alert behaviors.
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
│       │   └── EP-002/
│       │       ├── us_018/
│       │       │   ├── task_001_be_slot_search_cache_api.md
│       │       │   └── task_002_fe_slot_search_realtime_experience.md
│       │       └── us_019/
│       │           ├── task_001_be_booking_atomicity_preferred_slot_risk.md
│       │           └── us_019.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-005-slot-search.html
│               └── wireframe-SCR-006-booking-confirmation.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-005 base components are available and extended for confirmation behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/SlotSearchPage.tsx | Persist selection context and navigate to confirmation step |
| CREATE | app/src/pages/booking/BookingConfirmPage.tsx | Implement submit/loading/success/error states for booking confirmation |
| CREATE | app/src/components/booking/PreferredSlotSelector.tsx | Optional preferred unavailable slot selection component |
| CREATE | app/src/components/booking/BookingConflictBanner.tsx | Display and dismiss conflict message while keeping form state |
| CREATE | app/src/services/bookingApi.ts | Add booking confirmation API integration |
| CREATE | app/src/types/bookingConfirm.ts | Define confirmation request and response type contracts |
| MODIFY | app/src/context/BookingContext.tsx | Preserve non-slot fields through conflict refresh and retries |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Ensure toast/error behavior aligns with UXR-504 |
| MODIFY | app/src/components/booking/SlotResultsGrid.tsx | Add selected-slot callback and card state |
| MODIFY | app/src/router/AppRouter.tsx | Wire route to SCR-006 confirmation experience |

## External References
- https://react.dev/learn/managing-state
- https://react.dev/learn/preserving-and-resetting-state
- https://react.dev/reference/react/useEffect
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] npm run build succeeds for SPA
- [x] Booking flow remains <=5 steps from dashboard through confirmation
- [x] Booking submit shows loading state quickly and prevents duplicate submissions
- [x] Conflict response shows non-blocking message and refreshes slot calendar
- [x] Name and insurance entries are preserved after conflict-triggered refresh
- [x] Confirmation screen acknowledges preferred slot when selected and handles null selection correctly
- [x] Success toast/error banner behavior aligns with UXR-504
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add booking confirmation request/response types and API client
- [x] Extend booking context to preserve selected fields through retries
- [x] Implement optional preferred slot selector in confirmation flow
- [x] Implement confirmation submit loading and duplicate-click protection
- [x] Implement conflict banner plus slot calendar refresh behavior
- [x] Preserve name and insurance values after conflict handling
- [x] Implement SCR-006 success state with preferred-slot acknowledgment and toast behavior
- [ ] Validate SCR-005 and SCR-006 against wireframes and breakpoints
