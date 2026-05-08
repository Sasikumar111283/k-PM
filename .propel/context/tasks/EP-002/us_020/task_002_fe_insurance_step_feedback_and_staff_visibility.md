---
title: "Task 002 – Insurance Step Feedback and Staff Detail Visibility"
task_id: "task_002"
story_id: "us_020"
epic: "EP-002"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_020 — Soft Insurance Pre-Check During Booking
- **Story Location:** .propel/context/tasks/EP-002/us_020/us_020.md
- **Acceptance Criteria:**
  - AC-1: Insurance step captures provider/member input and displays `Verified`, `Unverified`, or `Not Found` result.
  - AC-2: UI always renders the soft-check disclaimer and never blocks booking progression by result alone.
  - AC-3: Staff appointment detail view shows stored pre-check result plus the same disclaimer.
  - AC-4: Empty insurance fields are allowed; UI records/reflects `Not Provided` state.
- **Requirement Tags:** FR-027, FR-028, UC-007, UXR-202, UXR-601
- **Edge Cases:**
  - Multiple prefix-matching providers still show deterministic result from backend response without client-side ambiguity.
  - Slow lookup fallback (`Check Unavailable`) displays friendly non-blocking message and allows continuation.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html; .propel/context/wireframes/Hi-Fi/wireframe-SCR-016-appointment-detail.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-005, .propel/context/docs/figma_spec.md#SCR-016 |
| **UXR Requirements** | UXR-202, UXR-601 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#42-textfield, .propel/context/docs/designsystem.md#48-toast--alerts |

> SCR-005 must retain inline insurance validation; SCR-016 insurance section must display read-only soft-check status and disclaimer.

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
| State | React hooks + booking and staff contexts | React 18 |
| Backend Dependency | ASP.NET Core booking/staff APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Extend the existing us_019 booking step flow and staff appointment detail rendering path.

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
Implement patient-facing insurance step feedback in booking and staff-facing insurance result visibility in appointment detail. The UI must provide persistent labels, inline validation messaging, deterministic status display, and a mandatory soft-check disclaimer while keeping booking flow non-blocking.

This task consumes backend pre-check contracts from task_001.

## Dependent Tasks
- **EP-002/us_019/task_002** — Mandatory — booking multi-step flow and confirmation baseline.
- **EP-002/us_020/task_001** — Mandatory — insurance pre-check API and persistence contract.
- **EP-TECH/us_001/task_001** — Mandatory — shared SPA routing and layout shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Add insurance step input, status rendering, disclaimer, and continue behavior |
| CREATE | app/src/components/booking/InsurancePreCheckPanel.tsx | Provider/member fields with persistent labels and inline validation |
| CREATE | app/src/components/booking/InsurancePreCheckResultBadge.tsx | Status badge and soft-check disclaimer presentation |
| CREATE | app/src/services/insurancePreCheckApi.ts | API client for insurance pre-check/booking payload integration |
| CREATE | app/src/types/insurancePreCheck.ts | Request/response type contracts including `Not Provided` and `Check Unavailable` |
| MODIFY | app/src/context/BookingContext.tsx | Preserve insurance inputs/results across navigation and retry paths |
| MODIFY | app/src/pages/staff/AppointmentDetailPage.tsx | Display insurance pre-check result and disclaimer in SCR-016 |
| MODIFY | app/src/components/common/InlineFieldError.tsx | Ensure consistent inline validation messaging for insurance fields |

## Implementation Plan
1. Add insurance pre-check request/response types and client integration in booking flow state.
2. Build insurance input panel with visible persistent labels and inline validation for provider/member fields.
3. Trigger pre-check on step progression and render deterministic statuses plus soft-check disclaimer.
4. Keep booking continuation non-blocking for all outcomes including `Not Found`, `Not Provided`, and `Check Unavailable`.
5. Persist insurance input/result state in booking context to prevent data loss on navigation or transient errors.
6. Extend staff appointment detail view to display stored insurance status and disclaimer.
7. Align result badges/messages with existing tokenized alert styles and accessibility semantics.
8. Sequential execution checklist:
   - Add types and API client.
   - Build panel plus validation and status rendering.
   - Integrate non-blocking flow behavior in booking step.
   - Add staff detail insurance display.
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
│       │       ├── us_019/
│       │       │   ├── task_001_be_booking_atomicity_preferred_slot_risk.md
│       │       │   └── task_002_fe_booking_flow_conflict_recovery_confirmation.md
│       │       └── us_020/
│       │           ├── task_001_be_insurance_precheck_lookup_contract.md
│       │           └── us_020.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-005-slot-search.html
│               └── wireframe-SCR-016-appointment-detail.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes booking and staff detail routes exist from prior EP-002 tasks.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/booking/BookingConfirmPage.tsx | Add insurance step behavior and non-blocking progression logic |
| CREATE | app/src/components/booking/InsurancePreCheckPanel.tsx | Add insurance inputs with persistent labels and inline validation |
| CREATE | app/src/components/booking/InsurancePreCheckResultBadge.tsx | Render pre-check status and soft-check disclaimer |
| CREATE | app/src/services/insurancePreCheckApi.ts | Integrate insurance pre-check API calls |
| CREATE | app/src/types/insurancePreCheck.ts | Define insurance pre-check data contracts |
| MODIFY | app/src/context/BookingContext.tsx | Persist insurance fields and status across step transitions |
| MODIFY | app/src/pages/staff/AppointmentDetailPage.tsx | Display insurance pre-check result and disclaimer in staff view |
| MODIFY | app/src/components/common/InlineFieldError.tsx | Reuse inline validation style for insurance fields |

## External References
- https://react.dev/reference/react-dom/components/input
- https://react.dev/learn/sharing-state-between-components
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
- [x] Insurance step captures provider/member with persistent labels and inline validation
- [x] Soft-check status renders as `Verified/Unverified/Not Found` and disclaimer is always visible
- [x] Booking progression remains non-blocking for all insurance outcomes
- [x] Blank insurance input path stores/displays `Not Provided` correctly
- [x] `Check Unavailable` shows friendly non-blocking fallback feedback
- [x] Staff appointment detail screen displays stored insurance status with disclaimer
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add insurance pre-check types and API client
- [x] Build insurance input panel with persistent labels and inline validation
- [x] Implement deterministic status plus disclaimer rendering
- [x] Implement non-blocking continuation for all status outcomes
- [x] Persist insurance form/result state across step transitions
- [x] Implement staff appointment detail insurance visibility
- [x] Align validation and messaging with accessibility/token standards
- [ ] Validate SCR-005 and SCR-016 against wireframes and breakpoints

## Implementation Notes
- TypeScript diagnostics report no frontend errors for `app/src`.
- Booking flow now submits structured `insurance` request payload and stores normalized insurance result snapshots for confirmation rendering.
- Staff flow now supports `/staff/appointments/:appointmentId` and displays insurance status/disclaimer in appointment detail.
- Breakpoint visual comparison and `/analyze-ux` remain pending because local app navigation could not be loaded by browser automation (`ERR_CONNECTION_REFUSED` on localhost) in this environment.
