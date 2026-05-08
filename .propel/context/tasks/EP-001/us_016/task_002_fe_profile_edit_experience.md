---
title: "Task 002 – Profile Edit UI with Inline Validation and Success Toast"
task_id: "task_002"
story_id: "us_016"
epic: "EP-001"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_016 — Patient Self-Service Profile Edit
- **Story Location:** .propel/context/tasks/EP-001/us_016/us_016.md
- **Acceptance Criteria:**
  - AC-1: SCR-011 loads with pre-populated demographic, contact, and insurance fields and persistent labels.
  - AC-2: Valid submit persists updates and shows success toast for 4 seconds.
  - AC-3: Invalid fields show inline errors without clearing other form values.
  - AC-4: Update completion aligns with backend audit-logged success response.
- **Requirement Tags:** FR-007, UXR-202, UXR-601, UXR-504
- **Edge Cases:**
  - Email already in use maps to inline field error and does not reset other edited values.
  - Rapid edits from multiple tabs should still display most recently returned server values after submit.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-011-profile.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-011 |
| **UXR Requirements** | UXR-202, UXR-601, UXR-504 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#42-textfield |

> SCR-011 required states: Default, Edit, Saving, Success, Error. Validate at 375px, 768px, and 1440px.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, edit, saving, success, error)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| Form State | Controlled components with React hooks | React 18 |
| Backend Dependency | ASP.NET Core profile API | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Keep form state and validation mapping in existing shared form utilities where available; avoid introducing duplicate validation frameworks.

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
Implement SCR-011 profile editing experience for authenticated patients: load and pre-populate form data, preserve visible labels, submit edits, show inline errors per-field, and display a 4-second success toast on completion. The UI must preserve valid user-entered values when a single field fails validation.

This task focuses on frontend behavior and consumes backend contracts from task_001.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — frontend app shell and route structure must exist.
- **EP-001/us_016/task_001** — Mandatory — profile read/update API contracts must be available.
- **EP-001/us_013/task_003** — Recommended — existing auth-area form and toast patterns should be reused.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/profile/ProfilePage.tsx | Implement SCR-011 data load, edit state, and submit flow |
| CREATE | app/src/components/profile/ProfileEditForm.tsx | Profile form with persistent labels and controlled inputs |
| CREATE | app/src/services/profileApi.ts | Profile GET/PUT API client methods |
| CREATE | app/src/types/profile.ts | Request/response types and field-error map |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Ensure success toast auto-dismisses at 4 seconds |
| MODIFY | app/src/utils/validationMapper.ts | Map backend field errors to inline form states |
| MODIFY | app/src/context/AuthSessionContext.tsx | Keep profile refresh synchronized after successful update |
| CREATE | app/src/hooks/useProfileFormState.ts | Encapsulate form state, dirty tracking, and reset behavior |

## Implementation Plan
1. Add profile API client and types for read/update contracts, including field-error payload support.
2. Build profile form component with controlled inputs and persistent visible labels for all fields.
3. Load profile data on SCR-011 entry and pre-populate form state without losing label visibility.
4. Implement submit flow with Saving state and disable duplicate submit while request is in-flight.
5. Map backend validation errors to inline field messages and keep other field values intact.
6. Render success toast for exactly 4 seconds after successful profile update.
7. Refresh local profile/session display data from updated response payload after save completes.
8. Validate responsive layout and state fidelity against SCR-011 wireframe and UXR mappings.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       ├── tasks/
│       │   └── EP-001/
│       │       └── us_016/
│       │           ├── task_001_be_patient_profile_update_api.md
│       │           └── us_016.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-011-profile.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes app source tree exists from foundational frontend work and extends existing profile/auth route area.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/profile/ProfilePage.tsx | Add profile load and update flow states for SCR-011 |
| CREATE | app/src/components/profile/ProfileEditForm.tsx | Render controlled profile form and inline errors |
| CREATE | app/src/services/profileApi.ts | Call profile read and update endpoints |
| CREATE | app/src/types/profile.ts | Define typed profile contracts and field error model |
| MODIFY | app/src/components/feedback/ToastHost.tsx | Enforce 4-second success toast timing |
| MODIFY | app/src/utils/validationMapper.ts | Convert backend validation payload into form errors |
| MODIFY | app/src/context/AuthSessionContext.tsx | Update cached profile data after successful save |
| CREATE | app/src/hooks/useProfileFormState.ts | Manage local profile form state and dirty flags |

## External References
- https://react.dev/reference/react-dom/components/input
- https://react.dev/learn/managing-state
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
- [x] SCR-011 loads profile values and fields are pre-populated with visible labels
- [x] Valid submit persists changes and displays success toast for 4 seconds
- [x] Invalid submission shows inline field errors and preserves other field values
- [x] Email-already-in-use response maps to specific inline email error
- [x] Saving state disables repeated submit until API call completes
- [x] Updated profile values are reflected in page state after success
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [x] Add profile API client and type-safe contracts
- [x] Build controlled profile edit form with persistent labels
- [x] Implement profile preload on page entry
- [x] Implement submit and saving states
- [x] Map and render inline validation errors per field
- [x] Show 4-second success toast after successful update
- [x] Refresh page/session profile state with updated values
- [ ] Validate SCR-011 UI against wireframe and UXR requirements
