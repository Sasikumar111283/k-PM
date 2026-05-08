---
title: "Task 002 – Slot Search UI with Auto-Refresh, Loading Skeleton, and Waitlist CTA"
task_id: "task_002"
story_id: "us_018"
epic: "EP-002"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_018 — Real-Time Slot Search with Redis-Cached Availability
- **Story Location:** .propel/context/tasks/EP-002/us_018/us_018.md
- **Acceptance Criteria:**
  - AC-1: SCR-005 date-range search renders available slots with start/end/type data.
  - AC-2: Cached freshness behavior is transparent to user while response remains fast.
  - AC-3: Slot list auto-refreshes within 30s so newly-booked slots disappear without manual reload.
  - AC-4: Empty result state shows "No slots available" and prominent "Join Waitlist" CTA.
- **Requirement Tags:** FR-009, NFR-001, NFR-020, UXR-101, UXR-501, UXR-502
- **Edge Cases:**
  - When backend cache is degraded and responses are slower, UI still shows timely loading indicators and preserves input selections.
  - Date ranges beyond 90 days show inline guidance and block submission.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-005 |
| **UXR Requirements** | UXR-101, UXR-501, UXR-502 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#42-textfield |

> SCR-005 required states: Default, Loading, Empty (no slots), Error, Conflict.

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
| State | React hooks + existing booking context/store | React 18 |
| Backend Dependency | ASP.NET Core slot search API | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Reuse existing booking flow components and step indicators; avoid introducing a parallel search state system.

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
Implement SCR-005 slot-search interaction with filter form, result rendering, loading skeleton within 200ms, automatic refresh cadence (<=30s), and empty-state waitlist CTA. UI should preserve selected filters and booking context when conflicts/refreshes occur.

This task covers frontend behavior only and consumes backend contracts from task_001.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — SPA shell and route setup.
- **EP-TECH/us_004/task_001** — Mandatory — authenticated patient route guard.
- **EP-002/us_018/task_001** — Mandatory — slot-search API and cache-invalidation behavior.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/booking/SlotSearchPage.tsx | SCR-005 orchestration for search, refresh, and states |
| CREATE | app/src/components/booking/SlotSearchForm.tsx | Date range and appointment type controls with validation |
| CREATE | app/src/components/booking/SlotResultsGrid.tsx | Slot card rendering and empty-state CTA |
| CREATE | app/src/components/booking/SlotLoadingSkeleton.tsx | Loading skeleton rendered within 200ms |
| CREATE | app/src/services/slotSearchApi.ts | API client for slot-search endpoint |
| CREATE | app/src/types/slotSearch.ts | Request/response contracts for search results |
| CREATE | app/src/context/BookingContext.tsx | Preserve filters and auto-refresh timer state |
| CREATE | app/src/components/booking/WaitlistCallout.tsx | Promote join-waitlist CTA for empty results |
| CREATE | app/src/components/booking/slot-search.css | SCR-005 component/page styling and responsive behavior |
| MODIFY | app/src/router/AppRouter.tsx | Adds protected patient route for slot search screen |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Adds patient navigation entry for booking flow |
| MODIFY | app/src/main.tsx | Wraps app with booking context provider |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Adds dashboard CTA entry point to SCR-005 |

## Implementation Plan
1. Implement slot-search form with date range and appointment type selectors and 90-day range validation.
2. Add API client integration and render loading skeleton immediately on request initiation.
3. Render slot results list/cards with start, end, and appointment type from response payload.
4. Implement auto-refresh timer to re-fetch search results within 30 seconds without full page reload.
5. Preserve search filters and form state across refresh cycles and transient errors.
6. Implement empty-result state with "No slots available" message and prominent waitlist CTA.
7. Handle conflict/error responses with non-blocking alert and list refresh behavior.
8. Sequential execution checklist:
   - Add contracts and API client.
   - Build form and validation.
   - Add loading/result/empty/error states.
   - Add periodic refresh and state preservation.
   - Validate wireframe responsiveness and behavior.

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
│       │       └── us_018/
│       │           ├── task_001_be_slot_search_cache_api.md
│       │           └── us_018.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-005-slot-search.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes booking route and shared context exist from prior EP-002 foundations.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/booking/SlotSearchPage.tsx | Implement SCR-005 search and auto-refresh orchestration |
| CREATE | app/src/components/booking/SlotSearchForm.tsx | Add search controls and range validation |
| CREATE | app/src/components/booking/SlotResultsGrid.tsx | Render slot list and empty-state handling |
| CREATE | app/src/components/booking/SlotLoadingSkeleton.tsx | Render loading placeholders quickly |
| CREATE | app/src/services/slotSearchApi.ts | Integrate slot-search endpoint |
| CREATE | app/src/types/slotSearch.ts | Define slot-search type contracts |
| CREATE | app/src/context/BookingContext.tsx | Persist filters and refresh interval state |
| CREATE | app/src/components/booking/WaitlistCallout.tsx | Add empty-result waitlist CTA behavior |
| CREATE | app/src/components/booking/slot-search.css | Add SCR-005 visual states and responsive layout rules |
| MODIFY | app/src/router/AppRouter.tsx | Wire patient protected route for slot search page |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Add Book Appointment navigation item |
| MODIFY | app/src/main.tsx | Register booking state provider around app shell |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Link dashboard flow to slot search |

## External References
- https://react.dev/learn/managing-state
- https://react.dev/reference/react-dom/components/input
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
- [x] Slot search returns and renders slot cards with start/end/type fields
- [x] Loading skeleton appears within 200ms of search request initiation
- [x] Slot results auto-refresh within 30 seconds without manual reload
- [x] Empty-result state shows no-slot message and visible Join Waitlist CTA
- [x] Date ranges beyond 90 days are blocked with inline validation message
- [x] Search filters persist across refreshes and transient failures
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add slot-search request/response contracts and API client
- [x] Build search form with 90-day validation constraints
- [x] Implement loading skeleton and result rendering states
- [x] Implement no-slot empty state with waitlist CTA
- [x] Implement 30-second auto-refresh without full reload
- [x] Preserve selected filters and step context across updates
- [x] Handle conflict/error responses non-blockingly
- [ ] Validate SCR-005 against wireframe and responsiveness targets
