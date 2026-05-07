---
title: "Task 002 – Reminder Configuration Screen Management on SCR-021"
task_id: "task_002"
story_id: "us_028"
epic: "EP-004"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_028 — Admin/Staff Reminder Configuration UI
- **Story Location:** .propel/context/tasks/EP-004/us_028/us_028.md
- **Acceptance Criteria:**
  - AC-1: SCR-021 loads and displays all configurations grouped by appointment type with interval/channel/template values.
  - AC-2: Editing configuration persists changes and communicates effect on future reminders.
  - AC-3: Adding interval shows success toast for 4 seconds.
  - AC-4: Template area documents supported merge tokens inline and supports validation behavior.
- **Requirement Tags:** FR-025, SCR-021, UXR-202, UXR-504, UXR-601
- **Edge Cases:**
  - If no custom configuration exists for appointment type, row shows warning banner for system defaults.
  - Invalid/unsupported template token input shows inline field validation error before submit.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-021-reminder-config.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-021 |
| **UXR Requirements** | UXR-202, UXR-504, UXR-601 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#52-toast-notifications |

> SCR-021 states: Default, Edit, Saving, Success.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, edit, saving, success)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + role-gated admin/staff state | React 18 |
| Backend Dependency | ASP.NET Core reminder configuration APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Extend existing Admin/Staff settings patterns for SCR-021.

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
Implement SCR-021 configuration management UI for Admin/Staff, enabling grouped configuration visibility, interval creation, inline template guidance, and save feedback states. The experience must remain accessible, role-appropriate, and consistent with system form and toast behavior.

This task consumes backend configuration contracts from task_001.

## Dependent Tasks
- **EP-004/us_028/task_001** — Mandatory — reminder configuration APIs and token metadata.
- **EP-TECH/us_001/task_001** — Mandatory — role-based SPA routing and auth shell.
- **EP-004/us_027/task_001** — Recommended — scheduler context for explanatory copy in UI.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/admin/ReminderConfigurationPage.tsx | SCR-021 screen with grouped configuration management |
| CREATE | app/src/services/reminderConfigurationApi.ts | Client for grouped read/create/update APIs |
| CREATE | app/src/types/reminderConfiguration.ts | Request/response and token-catalog contracts |
| CREATE | app/src/components/reminders/ReminderConfigTable.tsx | Grouped appointment-type configuration view |
| CREATE | app/src/components/reminders/ReminderTemplateEditor.tsx | Template input with inline supported token documentation |
| MODIFY | app/src/components/common/ToastHost.tsx | Enforce 4-second success toast behavior for saves |
| MODIFY | app/src/components/common/FormField.tsx | Ensure persistent labels and inline validation rendering |
| MODIFY | app/src/routes/AppRoutes.tsx | Add SCR-021 admin/staff route guard and navigation entry |

## Implementation Plan
1. Add SCR-021 route and role guard for Admin/Staff access.
2. Implement grouped configuration table with loading and edit states.
3. Add create and edit forms for interval, channel, and template fields.
4. Add persistent labels and inline validation errors for all form fields.
5. Render supported merge-token documentation under template textarea.
6. Show fallback warning row when no custom configuration exists for an appointment type.
7. Show success toast for 4 seconds after create/update operations.
8. Sequential execution checklist:
   - Add API/types.
   - Build grouped table and edit/create interactions.
   - Add template token helper and validation.
   - Add fallback warning and toast timing behavior.
   - Validate responsiveness and accessibility.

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
│       │       └── us_028/
│       │           ├── task_001_be_reminder_configuration_api_and_token_handling.md
│       │           └── us_028.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-021-reminder-config.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes Admin/Staff navigation shell is available and can host SCR-021 route.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/admin/ReminderConfigurationPage.tsx | Implement SCR-021 page and flow states |
| CREATE | app/src/services/reminderConfigurationApi.ts | Add API integration for reminder configuration management |
| CREATE | app/src/types/reminderConfiguration.ts | Define frontend contracts for configuration and token data |
| CREATE | app/src/components/reminders/ReminderConfigTable.tsx | Render grouped configuration rows by appointment type |
| CREATE | app/src/components/reminders/ReminderTemplateEditor.tsx | Add token documentation and template entry behaviors |
| MODIFY | app/src/components/common/ToastHost.tsx | Ensure save success toast auto-dismisses at 4 seconds |
| MODIFY | app/src/components/common/FormField.tsx | Ensure persistent labels and inline error support |
| MODIFY | app/src/routes/AppRoutes.tsx | Add and guard SCR-021 route |

## External References
- https://react.dev/learn/managing-state
- https://www.w3.org/WAI/WCAG22/quickref/
- https://developer.mozilla.org/docs/Web/Accessibility/ARIA

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA
- [ ] SCR-021 loads grouped reminder configurations by appointment type
- [ ] Edit and add actions persist successfully and refresh view state
- [ ] Success toast auto-dismisses after 4 seconds
- [ ] All form fields show persistent visible labels
- [ ] Invalid template input shows inline validation and blocks submit
- [ ] Fallback warning appears when no custom configuration exists
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add SCR-021 route with role-based access control
- [ ] Implement grouped configuration table rendering
- [ ] Implement create/edit forms for interval/channel/template
- [ ] Add persistent labels and inline validation behavior
- [ ] Add supported merge-token helper text below template field
- [ ] Add fallback warning state for default configuration usage
- [ ] Add 4-second success toast behavior after save
- [ ] Validate wireframe alignment, responsiveness, and accessibility
