---
title: "Task 002 – Intake Toggle Zero-Data-Loss Experience on SCR-008 and SCR-009"
task_id: "task_002"
story_id: "us_032"
epic: "EP-005"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_032 — AI-to-Manual Intake Toggle with Zero Data Loss
- **Story Location:** .propel/context/tasks/EP-005/us_032/us_032.md
- **Acceptance Criteria:**
  - AC-1: A persistent `Switch to Manual Form` control is visible at every step of SCR-008.
  - AC-2: AI-confirmed fields pre-populate SCR-009 after switching from AI mode.
  - AC-3: Manual values carry back into SCR-008 as resumed context after switching to AI.
  - AC-4: Repeated switching preserves data without corruption, duplication, or loss.
- **Requirement Tags:** FR-019, UXR-102, SCR-008, SCR-009, UXR-603
- **Edge Cases:**
  - Unmappable AI fields show a note below the manual form header without blocking form use.
  - Browser-close interruptions restore intake state from session storage on reopen.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-008-intake-ai-chat.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-008, .propel/context/docs/figma_spec.md#SCR-009 |
| **UXR Requirements** | UXR-102, UXR-202, UXR-601, UXR-603 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#48-chat-bubble-ai-intake--scr-008, .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#52-toast-notifications |

> The available wireframe is SCR-008. SCR-009 behavior must remain aligned with the existing manual-form layout while adding carryover-note messaging.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and related target screen states for the same journey
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + intake session context + sessionStorage | React 18 |
| Backend Dependency | ASP.NET Core intake mode transition APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> The toggle must stay visible and stateful across AI and manual intake screens.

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
Implement a persistent bidirectional intake toggle experience so patients can move between AI chat and manual form modes without losing work. The frontend must preserve confirmed or entered values in session storage, call handoff APIs for normalized carryover, render any non-blocking pre-population notes, and keep the toggle visible across both screens.

This task consumes backend transition contracts from task_001 and builds on the existing AI and manual intake experiences.

## Dependent Tasks
- **EP-005/us_032/task_001** — Mandatory — intake mode transition and restore APIs.
- **EP-005/us_030/task_003** — Mandatory — SCR-008 AI intake baseline.
- **EP-005/us_031/task_002** — Mandatory — SCR-009 manual form baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/intake/AiConversationalIntakePage.tsx | Keep switch control persistently visible and trigger handoff to manual |
| MODIFY | app/src/pages/intake/ManualIntakePage.tsx | Load AI-confirmed carryover values and note metadata |
| CREATE | app/src/services/intakeModeTransitionApi.ts | Client for AI-manual and manual-AI carryover endpoints |
| CREATE | app/src/types/intakeModeTransition.ts | Snapshot, carryover note, and restore-state contracts |
| MODIFY | app/src/components/intake/ManualSwitchBanner.tsx | Support persistent cross-mode toggle on both screens |
| MODIFY | app/src/context/IntakeContext.tsx | Maintain canonical local intake state and sessionStorage restore |
| MODIFY | app/src/routes/AppRoutes.tsx | Preserve route transitions and restore logic between SCR-008 and SCR-009 |
| CREATE | app/src/hooks/useIntakeSessionRestore.ts | Centralize sessionStorage save and restore behavior |

## Implementation Plan
1. Keep the toggle control visible in all AI and manual intake states without relying on scroll position.
2. Add sessionStorage-backed canonical intake state updated on each confirmation or field change.
3. On AI-to-manual switch, request normalized carryover snapshot and pre-populate manual fields.
4. On manual-to-AI switch, send manual values into resumable AI context and restore AI screen state.
5. Render non-blocking note when some AI-captured values cannot be pre-populated.
6. Restore last saved intake state after browser-close interruption.
7. Prevent duplication or corruption by reconciling client state against returned normalized snapshots.
8. Sequential execution checklist:
   - Add transition API and types.
   - Add canonical intake context and sessionStorage restore hook.
   - Add AI-to-manual pre-population.
   - Add manual-to-AI resumed context.
   - Add repeated-switch integrity and note rendering.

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
│       │       └── us_032/
│       │           ├── task_001_be_intake_mode_handoff_and_session_restore.md
│       │           └── us_032.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-008-intake-ai-chat.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-008 and SCR-009 are already present and can share a common intake context.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/intake/AiConversationalIntakePage.tsx | Add persistent toggle and manual handoff trigger |
| MODIFY | app/src/pages/intake/ManualIntakePage.tsx | Add AI carryover pre-population and note rendering |
| CREATE | app/src/services/intakeModeTransitionApi.ts | Add handoff API integration |
| CREATE | app/src/types/intakeModeTransition.ts | Define carryover and restore contracts |
| MODIFY | app/src/components/intake/ManualSwitchBanner.tsx | Keep switch available across both modes |
| MODIFY | app/src/context/IntakeContext.tsx | Persist canonical intake state and restore snapshots |
| MODIFY | app/src/routes/AppRoutes.tsx | Preserve cross-screen transitions |
| CREATE | app/src/hooks/useIntakeSessionRestore.ts | Implement sessionStorage save and restore hook |

## External References
- https://react.dev/learn/preserving-and-resetting-state
- https://developer.mozilla.org/docs/Web/API/Window/sessionStorage
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [ ] npm run build succeeds for SPA
- [ ] Toggle remains visible at all AI intake steps
- [ ] AI-confirmed values pre-populate corresponding manual fields after switch
- [ ] Manual values resume into AI context after switching back
- [ ] Repeated switching causes no data loss, duplication, or corruption
- [ ] Unmappable fields show non-blocking note below manual form header
- [ ] Browser-close restore reloads the latest intake state from session storage
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add intake mode transition API client and contracts
- [ ] Keep toggle persistently visible on SCR-008 and SCR-009
- [ ] Pre-populate manual form from AI-confirmed values
- [ ] Resume AI context from manual form values
- [ ] Add non-blocking note for unmappable fields
- [ ] Add sessionStorage save and restore behavior
- [ ] Validate repeated-switch zero-data-loss behavior
- [ ] Validate wireframe alignment, responsiveness, and accessibility
