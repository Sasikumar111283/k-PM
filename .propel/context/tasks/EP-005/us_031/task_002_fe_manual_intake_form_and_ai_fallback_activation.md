---
title: "Task 002 – Manual Intake Form and AI Fallback Activation on SCR-009"
task_id: "task_002"
story_id: "us_031"
epic: "EP-005"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_031 — Manual Intake Form as Always-Available Alternative
- **Story Location:** .propel/context/tasks/EP-005/us_031/us_031.md
- **Acceptance Criteria:**
  - AC-1: SCR-009 renders all intake fields with persistent visible labels matching AI data model.
  - AC-2: Submit creates or updates a manual IntakeRecord through the API without AI processing.
  - AC-3: Inline validation errors appear beneath invalid fields and valid values are preserved.
  - AC-4: When AI is unavailable, manual intake becomes the active intake method automatically.
- **Requirement Tags:** FR-018, UC-004, AIR-007, SCR-009, UXR-202, UXR-601, UXR-603
- **Edge Cases:**
  - If AI becomes available mid-session, the form stays in manual mode unless patient explicitly switches.
  - If an appointment already has submitted intake, the screen loads in edit mode instead of creating a duplicate record.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-009-intake-manual.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-009 |
| **UXR Requirements** | UXR-102, UXR-202, UXR-601, UXR-503, UXR-603 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#52-toast-notifications |

> SCR-009 states: Default, Loading, Validation, Success.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, validation, success)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + intake session state | React 18 |
| Backend Dependency | ASP.NET Core manual intake APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> SCR-009 must remain fully usable as a standalone intake path and as the automatic fallback when AI is unavailable.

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
Implement the patient-facing manual intake form on SCR-009 so the full intake data model can be entered, validated, submitted, and edited without relying on the AI pipeline. The screen must preserve user input on validation failure, automatically activate as the primary path when AI is unavailable, and still allow deliberate switching when the patient chooses it.

This task consumes backend contracts from task_001 and shared intake state patterns from EP-005/us_030.

## Dependent Tasks
- **EP-005/us_031/task_001** — Mandatory — manual intake load, submit, and availability APIs.
- **EP-005/us_030/task_003** — Recommended — shared intake state and AI/manual switch patterns.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated SPA shell and routing.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/intake/ManualIntakePage.tsx | SCR-009 manual intake page with edit and fallback states |
| CREATE | app/src/services/manualIntakeApi.ts | Client for manual intake load and submit endpoints |
| CREATE | app/src/types/manualIntake.ts | Manual intake field, validation, and availability contracts |
| CREATE | app/src/components/intake/ManualIntakeForm.tsx | Structured intake form fields and submit behavior |
| CREATE | app/src/components/intake/IntakeValidationSummary.tsx | Inline and top-level validation rendering support |
| MODIFY | app/src/context/IntakeContext.tsx | Preserve form values across validation errors and AI/manual mode selection |
| MODIFY | app/src/components/intake/ManualSwitchBanner.tsx | Support automatic activation messaging when AI is unavailable |
| MODIFY | app/src/routes/AppRoutes.tsx | Route SCR-009 as standalone and fallback intake path |

## Implementation Plan
1. Add SCR-009 route and load full manual intake field set for the current appointment.
2. Implement structured form fields for conditions, medications, allergies, symptoms, and vitals with persistent labels.
3. Implement submit flow that preserves valid entered data when validation fails.
4. Load existing intake into edit mode when one already exists for the appointment.
5. Add automatic manual-mode activation when AI availability endpoint reports outage or fallback mode.
6. Keep manual form stable if AI becomes available during entry unless patient explicitly switches.
7. Add success state and friendly AI-unavailable alert copy without exposing technical errors.
8. Sequential execution checklist:
   - Add API and type contracts.
   - Build full manual form field set.
   - Add validation and preservation behavior.
   - Add edit-mode load behavior.
   - Add automatic fallback activation and responsive validation.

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
│       │       └── us_031/
│       │           ├── task_001_be_manual_intake_persistence_and_edit_mode.md
│       │           └── us_031.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-009-intake-manual.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes the AI intake path can hand off to SCR-009 using shared intake context.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/intake/ManualIntakePage.tsx | Implement SCR-009 manual intake experience |
| CREATE | app/src/services/manualIntakeApi.ts | Add API integration for load and submit flows |
| CREATE | app/src/types/manualIntake.ts | Define manual intake data and validation contracts |
| CREATE | app/src/components/intake/ManualIntakeForm.tsx | Render structured intake form fields |
| CREATE | app/src/components/intake/IntakeValidationSummary.tsx | Provide validation feedback support |
| MODIFY | app/src/context/IntakeContext.tsx | Preserve form values and intake mode state |
| MODIFY | app/src/components/intake/ManualSwitchBanner.tsx | Support automatic fallback activation messaging |
| MODIFY | app/src/routes/AppRoutes.tsx | Add SCR-009 fallback and standalone routing |

## External References
- https://react.dev/learn/reacting-to-input-with-state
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
- [ ] SCR-009 renders all required intake fields with persistent visible labels
- [ ] Validation errors render inline beneath invalid fields and preserve valid values
- [ ] Submit creates or updates manual intake successfully
- [ ] Existing intake loads in edit mode for repeat visits
- [ ] Manual intake auto-activates when AI is unavailable
- [ ] Manual form stays active mid-session unless patient explicitly switches
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add SCR-009 route and manual intake API client
- [ ] Implement full manual intake field set with persistent labels
- [ ] Implement inline validation with value preservation
- [ ] Implement existing-record edit mode load behavior
- [ ] Implement automatic manual fallback activation when AI is unavailable
- [ ] Keep manual mode stable unless patient explicitly switches
- [ ] Validate wireframe alignment and responsive behavior
- [ ] Validate accessibility and uninterrupted clinical fallback behavior
