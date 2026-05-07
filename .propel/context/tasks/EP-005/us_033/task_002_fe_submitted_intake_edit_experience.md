---
title: "Task 002 – Submitted Intake Edit Experience on SCR-009"
task_id: "task_002"
story_id: "us_033"
epic: "EP-005"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_033 — Patient Self-Service Intake Edit Post-Submission
- **Story Location:** .propel/context/tasks/EP-005/us_033/us_033.md
- **Acceptance Criteria:**
  - AC-1: Dashboard intake section opens a recognisable edit state with pre-populated values and `Save Changes` action.
  - AC-2: Saving edits shows success toast for 4 seconds after persistence.
  - AC-3: Invalid fields show inline errors and preserve other values.
  - AC-4: Edit flow remains patient self-service without staff intervention.
- **Requirement Tags:** FR-020, SCR-009, UXR-504, UXR-601, UXR-202
- **Edge Cases:**
  - If no IntakeRecord exists, `Edit Intake` is hidden and `Start Intake` is shown.
  - Significant patient changes are allowed in Phase 1 with simple replace semantics and no extra warnings.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-009-intake-manual.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-009 |
| **UXR Requirements** | UXR-202, UXR-504, UXR-601 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#52-toast-notifications |

> SCR-009 states relevant to this story: Default, Loading, Validation, Success, Edit.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and required edit-state variations
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + intake session state | React 18 |
| Backend Dependency | ASP.NET Core intake edit APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> The edit experience should reuse the existing manual intake layout while clearly indicating edit mode.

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
Implement the patient-facing submitted-intake edit flow on SCR-009 so patients can reopen their existing intake, edit values, and save updates with clear inline validation and success feedback. The UI must differentiate edit mode from first-time intake, preserve entered values on validation failure, and suppress edit entry entirely when no submitted intake exists.

This task consumes backend edit contracts from task_001 and reuses the established manual intake form structure.

## Dependent Tasks
- **EP-005/us_033/task_001** — Mandatory — intake edit load/save APIs and audit logging.
- **EP-005/us_031/task_002** — Mandatory — baseline SCR-009 manual form implementation.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated patient routing and dashboard shell.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/intake/ManualIntakePage.tsx | Add recognisable edit mode and save-changes flow |
| CREATE | app/src/services/intakeEditApi.ts | Client for load and save submitted-intake edit APIs |
| CREATE | app/src/types/intakeEdit.ts | Edit-mode contracts and no-record state models |
| MODIFY | app/src/components/intake/ManualIntakeForm.tsx | Support pre-populated edit state and `Save Changes` action |
| MODIFY | app/src/components/intake/IntakeValidationSummary.tsx | Reuse inline validation for edit submits |
| MODIFY | app/src/components/common/ToastHost.tsx | Enforce 4-second success toast for edit saves |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Show `Edit Intake` only when submitted intake exists |
| MODIFY | app/src/context/IntakeContext.tsx | Hydrate current submitted values into edit mode |

## Implementation Plan
1. Load submitted intake data from dashboard into SCR-009 edit mode.
2. Reuse manual form fields with pre-populated values and clear edit-state cues.
3. Replace initial-submit CTA with `Save Changes` when editing.
4. Preserve non-invalid values on validation failure and render inline errors beneath invalid fields.
5. Show success toast for 4 seconds after successful save.
6. Hide edit entry point when there is no existing submitted intake and show `Start Intake` instead.
7. Keep edit flow responsive and accessible at existing manual form breakpoints.
8. Sequential execution checklist:
   - Add edit API and types.
   - Hydrate submitted intake values.
   - Add edit-state CTA and labels.
   - Add success toast and validation preservation.
   - Add dashboard entry-point gating.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-005/
│       │       └── us_033/
│       │           ├── task_001_be_intake_self_service_edit_and_audit_logging.md
│       │           └── us_033.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-009-intake-manual.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-009 already exists and can be extended into an edit state rather than duplicated.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/intake/ManualIntakePage.tsx | Add submitted-intake edit mode and save behavior |
| CREATE | app/src/services/intakeEditApi.ts | Add intake edit API integration |
| CREATE | app/src/types/intakeEdit.ts | Define edit-mode and no-record contracts |
| MODIFY | app/src/components/intake/ManualIntakeForm.tsx | Support pre-populated edit form and `Save Changes` CTA |
| MODIFY | app/src/components/intake/IntakeValidationSummary.tsx | Reuse validation rendering for edit flow |
| MODIFY | app/src/components/common/ToastHost.tsx | Show 4-second success toast for saved edits |
| MODIFY | app/src/pages/dashboard/PatientDashboardPage.tsx | Gate `Edit Intake` vs `Start Intake` entry point |
| MODIFY | app/src/context/IntakeContext.tsx | Hydrate and preserve submitted intake state |

## External References
- https://react.dev/learn/sharing-state-between-components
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
- [ ] `Edit Intake` opens SCR-009 in recognisable edit mode with pre-populated values
- [ ] `Save Changes` persists updates and shows success toast for 4 seconds
- [ ] Invalid fields show inline errors and preserve other entered values
- [ ] `Edit Intake` is hidden when no submitted intake exists
- [ ] `Start Intake` is shown instead when no submitted intake exists
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add intake edit API client and contracts
- [ ] Hydrate submitted intake into SCR-009 edit mode
- [ ] Add `Save Changes` edit CTA and visible edit-state cues
- [ ] Preserve values on validation failure with inline errors
- [ ] Show 4-second success toast after save
- [ ] Gate dashboard entry point between `Edit Intake` and `Start Intake`
- [ ] Validate wireframe alignment and responsiveness
- [ ] Validate accessibility and patient self-service edit behavior
