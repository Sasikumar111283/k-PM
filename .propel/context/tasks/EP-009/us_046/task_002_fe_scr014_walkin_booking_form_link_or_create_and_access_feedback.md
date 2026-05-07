---
title: "Task 002 – SCR-014 Walk-In Booking Form, Link-or-Create, and Access Feedback"
task_id: "task_002"
story_id: "us_046"
epic: "EP-009"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_046 — Staff Walk-In Booking with Optional Patient Account
- **Story Location:** .propel/context/tasks/EP-009/us_046/us_046.md
- **Acceptance Criteria:**
  - AC-1: SCR-014 is accessible for Staff role and non-Staff users receive blocked access handling.
  - AC-2: Minimum name + phone flow submits successfully for walk-in booking without required account creation.
  - AC-3: Toggle-based optional account creation captures extra fields and submits with booking.
  - AC-4: Existing patient suggestions support explicit link-or-create user choice.
  - AC-5: Booking success and account-creation failure are communicated distinctly.
- **Requirement Tags:** FR-008, FR-029, FR-030, UC-008
- **Edge Cases:**
  - No-slot scenario should still allow queue submission and show no-slot queue messaging.
  - Account-creation failure should show a non-blocking error message while preserving booking success state.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-014-walkin-booking.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-014 |
| **UXR Requirements** | UXR-202, UXR-601, UXR-302 |
| **Design Tokens** | .propel/context/docs/designsystem.md#staff-screens--desktop-priority-uxr-302, .propel/context/docs/designsystem.md#accessibility--wcag-22-aa-minimum |

> Preserve desktop-first staff workflow while keeping labels persistent and validation inline.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, validation, success, no-slots)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + staff booking context | React 18 |
| Backend Dependency | ASP.NET Core walk-in endpoints | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |

> Form labels must stay visible and validation must render inline per UXR-202 and UXR-601.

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
Implement SCR-014 walk-in booking UI so Staff can create bookings quickly with minimum demographics, optionally create patient accounts, or link to existing patient records. The screen must include inline validation and persistent labels, and it must surface split outcomes when booking succeeds but account creation fails.

This task owns SCR-014 data-entry interaction flow, link-or-create controls, Staff-only access handling feedback, and no-slot queue-state messaging.

## Dependent Tasks
- **EP-009/us_046/task_001** — Mandatory — requires walk-in create/search API contracts and response semantics.
- **EP-TECH/us_004/task_001** — Mandatory — requires auth role context and Staff access enforcement.
- **EP-DATA-I/us_007/task_001** — Recommended — existing patient model fields and appointment linkage.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/staff/WalkInBookingPage.tsx | Implement SCR-014 form and submission orchestration |
| CREATE | app/src/components/walkin/WalkInBookingForm.tsx | Minimum demographic fields and inline validation rendering |
| CREATE | app/src/components/walkin/WalkInPatientMatchPicker.tsx | Existing-patient suggestion and explicit link-or-create choice |
| CREATE | app/src/components/walkin/OptionalPatientAccountFields.tsx | Toggle-driven account-create field group |
| MODIFY | app/src/services/walkInBookingApi.ts | Add walk-in create and patient-match search calls |
| MODIFY | app/src/types/walkInBooking.ts | Add request/response models for split booking/account outcomes |
| MODIFY | app/src/routes/AppRoutes.tsx | Add Staff route guard and blocked-access redirect/feedback |
| MODIFY | app/src/context/StaffQueueContext.tsx | Refresh queue data after walk-in create success |

## Implementation Plan
1. Build SCR-014 form shell aligned with wireframe default/loading/validation/success/no-slots states.
2. Enforce persistent visible labels and inline required-field validation behavior.
3. Implement minimum demographics submit path for no-account walk-in flow.
4. Implement optional account toggle and conditional additional fields.
5. Implement patient-match lookup with explicit link-or-create selection controls.
6. Add Staff-only route guard behavior and non-Staff blocked-access feedback.
7. Render split outcome states when booking succeeds but account creation fails.
8. Refresh queue context and navigate to next staff workflow state after successful booking.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   ├── EP-008/
│       │   │   ├── us_044/
│       │   │   └── us_045/
│       │   └── EP-009/
│       │       └── us_046/
│       │           ├── us_046.md
│       │           └── task_001_be_staff_walkin_booking_rbac_and_optional_account_transaction_flow.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-014-walkin-booking.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Scope is focused on SCR-014 workflow behavior and does not redesign unrelated staff screens.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/staff/WalkInBookingPage.tsx | Add SCR-014 screen orchestration and status handling |
| CREATE | app/src/components/walkin/WalkInBookingForm.tsx | Add minimum demographics form with inline validation |
| CREATE | app/src/components/walkin/WalkInPatientMatchPicker.tsx | Add explicit link-or-create patient selection component |
| CREATE | app/src/components/walkin/OptionalPatientAccountFields.tsx | Add optional account-create field section |
| MODIFY | app/src/services/walkInBookingApi.ts | Add walk-in create and patient-match endpoints |
| MODIFY | app/src/types/walkInBooking.ts | Add typed contracts for request and split-result responses |
| MODIFY | app/src/routes/AppRoutes.tsx | Register Staff-only SCR-014 route behavior |
| MODIFY | app/src/context/StaffQueueContext.tsx | Trigger queue refresh after walk-in create |

## External References
- https://react.dev/learn/sharing-state-between-components
- https://react.dev/learn/conditional-rendering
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
- [ ] Non-Staff role access to SCR-014 shows blocked-access handling path.
- [ ] Name + phone minimum flow creates walk-in booking successfully.
- [ ] Optional account-create toggle flow submits and links account when successful.
- [ ] Patient match suggestions allow explicit link-or-create selection.
- [ ] Inline validation errors render per field and block invalid submit.
- [ ] No-slot state allows queue-only booking flow and shows correct feedback.
- [ ] Booking success with account-create failure displays split, non-blocking feedback.
- [ ] Visual comparison completed at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Build SCR-014 form screen and state container
- [ ] Add persistent labels and inline validation behavior
- [ ] Implement minimum-demographics submit flow
- [ ] Implement optional account-create toggle and field set
- [ ] Implement patient match lookup and link-or-create chooser
- [ ] Add Staff-only route guard and blocked-access messaging
- [ ] Handle split booking-success/account-failure UI feedback
- [ ] Refresh queue state after walk-in booking success
