---
title: "Task 003 – AI Intake Chat and Confirmation Experience on SCR-008"
task_id: "task_003"
story_id: "us_030"
epic: "EP-005"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_030 — AI Conversational Intake with Patient Confirmation
- **Story Location:** .propel/context/tasks/EP-005/us_030/us_030.md
- **Acceptance Criteria:**
  - AC-1: SCR-008 loads as default intake experience and shows typing indicator within 1 second of first message submission.
  - AC-2: Each extracted item is shown as a confirmation card that the patient must accept or correct before it is saved.
  - AC-3: Corrections replace AI suggestions in the confirmed intake state.
  - AC-5: Timeout path displays fallback message and clear manual-form CTA with no indefinite spinner.
  - AC-6: Large-input handling remains transparent to the patient while preserving interaction continuity.
- **Requirement Tags:** FR-017, UC-004, UXR-503, UXR-204, UXR-102, UXR-603, SCR-008
- **Edge Cases:**
  - Schema-invalid or unparseable AI responses show a rephrase prompt and manual-form option without exposing raw errors.
  - AI unavailability state shows friendly fallback with visible manual-form CTA and preserves already entered data.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-008 |
| **UXR Requirements** | UXR-102, UXR-204, UXR-501, UXR-503, UXR-603 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#48-chat-bubble-ai-intake--scr-008, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#52-toast-notifications |

> SCR-008 states: Default, Typing, Confirmation, Fallback, Error.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, typing, confirmation, fallback, error)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + intake session state | React 18 |
| Backend Dependency | ASP.NET Core conversational intake APIs | .NET 8 LTS |
| AI Dependency | FastAPI conversational AI sidecar via backend | Python 3.11+ |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |

> SCR-008 must preserve manual-form escape hatch at every step and remain fully functional on mobile.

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
Implement the patient-facing AI conversational intake experience on SCR-008, including chat messaging, typing indicator, extracted-item confirmation cards, correction flows, timeout and unavailability fallbacks, and persistent access to the manual form. The screen must never auto-save AI output and must clearly separate AI suggestions from patient-confirmed intake data.

This task consumes the AI extraction and backend persistence contracts from task_001 and task_002.

## Dependent Tasks
- **EP-005/us_030/task_001** — Mandatory — AI extraction pipeline and fallback states.
- **EP-005/us_030/task_002** — Mandatory — confirmation-first persistence APIs.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated SPA shell and routing.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/intake/AiConversationalIntakePage.tsx | SCR-008 page with chat, confirmation cards, and fallback states |
| CREATE | app/src/services/conversationalIntakeApi.ts | Client for AI extraction, confirmation, correction, and submit APIs |
| CREATE | app/src/types/conversationalIntake.ts | Chat message, candidate item, confirmation, and fallback state contracts |
| CREATE | app/src/components/intake/AiChatThread.tsx | Chat transcript with ARIA live announcements |
| CREATE | app/src/components/intake/ConfirmedItemCard.tsx | Accept or correct UI for extracted items |
| CREATE | app/src/components/intake/ManualSwitchBanner.tsx | Persistent switch-to-manual control with state carryover |
| MODIFY | app/src/context/IntakeContext.tsx | Preserve AI session state across confirmation and manual-mode switch |
| MODIFY | app/src/routes/AppRoutes.tsx | Route SCR-008 and handoff to manual SCR-009 |

## Implementation Plan
1. Add SCR-008 route and initialize AI conversational intake as the default path for UC-004.
2. Implement chat thread UI with typing indicator appearing within 1 second and `aria-live="polite"` announcements.
3. Render extracted candidate items as confirmation cards requiring accept or correction before submit.
4. Preserve corrected values as the only confirmed values in client state.
5. Add persistent manual-form switch control at every step and carry over already entered data.
6. Implement timeout, invalid-response, and AI-unavailable fallback states with friendly guidance.
7. Prevent indefinite spinner behavior and keep interaction available on mobile breakpoints.
8. Sequential execution checklist:
   - Add API and state contracts.
   - Build chat thread and typing state.
   - Build confirmation card workflow.
   - Add manual switch carryover.
   - Add fallback states and accessibility behaviors.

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
│       │       └── us_030/
│       │           ├── task_001_ai_conversational_intake_extraction_and_guardrails.md
│       │           ├── task_002_be_intake_confirmation_persistence_and_risk_recalc.md
│       │           └── us_030.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-008-intake-ai-chat.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-009 manual intake form exists as the fallback destination.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/intake/AiConversationalIntakePage.tsx | Implement SCR-008 AI intake experience |
| CREATE | app/src/services/conversationalIntakeApi.ts | Add API integration for chat and confirmation flows |
| CREATE | app/src/types/conversationalIntake.ts | Define AI intake state and payload contracts |
| CREATE | app/src/components/intake/AiChatThread.tsx | Render accessible chat messages and typing indicator |
| CREATE | app/src/components/intake/ConfirmedItemCard.tsx | Implement accept and correction flow for extracted items |
| CREATE | app/src/components/intake/ManualSwitchBanner.tsx | Provide persistent switch-to-manual CTA |
| MODIFY | app/src/context/IntakeContext.tsx | Preserve AI and manual handoff state |
| MODIFY | app/src/routes/AppRoutes.tsx | Add SCR-008 route and manual handoff navigation |

## External References
- https://react.dev/learn/updating-objects-in-state
- https://www.w3.org/WAI/WCAG22/quickref/
- https://developer.mozilla.org/docs/Web/Accessibility/ARIA/ARIA_Live_Regions

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA
- [ ] SCR-008 loads as the default intake experience
- [ ] Typing indicator appears within 1 second of first patient message submission
- [ ] Extracted items require explicit accept or correction before submit
- [ ] Corrected values replace AI suggestions in confirmed state
- [ ] Manual-form switch remains visible and preserves entered data
- [ ] Timeout and AI-unavailable states show friendly fallback with no indefinite spinner
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add SCR-008 page and conversational intake routing
- [ ] Implement accessible chat thread and typing indicator
- [ ] Implement extracted-item confirmation cards with correction flow
- [ ] Preserve corrected values as confirmed client state
- [ ] Add persistent switch-to-manual control with data carryover
- [ ] Implement timeout and AI-unavailable fallback states
- [ ] Validate wireframe alignment and responsive behavior
- [ ] Validate accessibility and confirmation-first UX behavior
