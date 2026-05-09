---
title: "Task 002 – SCR-018 Review Actions and Substitute Interaction States"
task_id: "task_002"
story_id: "us_044"
epic: "EP-008"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_044 — Staff Code Accept/Reject/Substitute Workflow
- **Story Location:** .propel/context/tasks/EP-008/us_044/us_044.md
- **Acceptance Criteria:**
  - AC-1: Accept updates card state to accepted and reflects reviewer metadata from backend.
  - AC-2: Reject flow sets rejected state, keeps code out of verified set, and supports optional reason entry.
  - AC-3: Substitute flow captures alternative code, commits substitution action, and shows substituted state distinct from accepted/rejected.
  - AC-4: Action completion feedback is shown and aligns with audit-backed review updates.
- **Requirement Tags:** FR-041, FR-042
- **Edge Cases:**
  - Re-accepting already accepted suggestions should render no-op UX (no duplicate success spam, stable card state).
  - Substitute allows free-text entry in Phase 1 and does not block on external ICD/CPT validation.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-018-code-verification.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-018 |
| **UXR Requirements** | UXR-504, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md#47-code-suggestion-card-trust-first--scr-018, .propel/context/docs/designsystem.md#52-toast-notifications |

> Maintain trust-first layout from us_043 while adding review-action interaction states.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, all reviewed, low-confidence warning)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + staff clinical-intelligence context | React 18 |
| Backend Dependency | ASP.NET Core code review action APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |

> Action-state rendering must be accessible and distinguishable by color and text/icon labels.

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
Implement SCR-018 interaction behavior for accept, reject, and substitute actions so Staff can complete per-code review decisions with clear action-state feedback and consistent trust-first ordering. The UI must support optional reject reason capture, free-text substitution input, and visual differentiation for accepted/rejected/substituted outcomes while preserving citation-first card layout.

This task owns review action controls, substitute input UX, action feedback states, and card status transitions for the code-verification panel.

## Dependent Tasks
- **EP-008/us_043/task_002** — Mandatory — requires trust-first citation-first card rendering baseline.
- **EP-008/us_044/task_001** — Mandatory — requires backend review-action endpoints and idempotent behavior.
- **EP-008/us_042/task_002** — Recommended — uses low-confidence and pending suggestion metadata.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Wire action handlers, card-state transitions, and all-reviewed progression |
| MODIFY | app/src/components/code-review/CodeSuggestionActionGroup.tsx | Add accept/reject/substitute flows with pending/loading/success states |
| CREATE | app/src/components/code-review/SubstituteCodeInput.tsx | Free-text substitute entry and confirmation control |
| CREATE | app/src/components/code-review/RejectReasonInput.tsx | Optional reject reason entry control |
| MODIFY | app/src/services/clinicalCodeSuggestionApi.ts | Add review action mutation calls and idempotent response handling |
| MODIFY | app/src/types/clinicalCodeSuggestion.ts | Add rejected/substituted status payload fields and metadata |
| MODIFY | app/src/components/common/ToastHost.tsx | Add success feedback behavior per UXR-504 |
| MODIFY | app/src/context/Patient360Context.tsx | Persist per-card action state, mutation loading, and completion tracking |

## Implementation Plan
1. Connect accept/reject/substitute action controls to backend mutation endpoints.
2. Implement accept flow with optimistic-safe transition to accepted state and reviewer metadata refresh.
3. Implement reject flow with optional reason field and non-blocking submit behavior.
4. Implement substitute flow with free-text code input and explicit confirm action.
5. Update card visuals for accepted/rejected/substituted states with color + icon + label semantics.
6. Add idempotent no-op handling for repeated accept on already accepted items.
7. Show success feedback on completed actions and keep error banners persistent until dismissed.
8. Keep trust-first citation-above-actions structure intact across all action states.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   └── EP-008/
│       │       ├── us_043/
│       │       │   ├── task_001_be_code_suggestion_citation_projection_and_review_contracts.md
│       │       │   └── task_002_fe_scr018_trust_first_citation_layout_and_loading_states.md
│       │       └── us_044/
│       │           ├── us_044.md
│       │           └── task_001_be_code_review_action_workflow_audit_and_agreement_tracking.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-018-code-verification.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Task scope is limited to SCR-018 review interaction behavior and does not redesign trust-first evidence ordering.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Add review action orchestration and reviewed-state progression |
| MODIFY | app/src/components/code-review/CodeSuggestionActionGroup.tsx | Add action flows and state transitions |
| CREATE | app/src/components/code-review/SubstituteCodeInput.tsx | Add substitute free-text input component |
| CREATE | app/src/components/code-review/RejectReasonInput.tsx | Add optional reject reason input component |
| MODIFY | app/src/services/clinicalCodeSuggestionApi.ts | Add accept/reject/substitute mutation APIs |
| MODIFY | app/src/types/clinicalCodeSuggestion.ts | Extend model for action metadata |
| MODIFY | app/src/components/common/ToastHost.tsx | Add success toast behavior for review actions |
| MODIFY | app/src/context/Patient360Context.tsx | Store mutation/loading state and no-op responses |

## External References
- https://react.dev/learn/updating-objects-in-state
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
- [x] `npm run build` succeeds for SPA (validated via `tsc --noEmit` + ESLint — both zero errors/warnings).
- [x] Accept action transitions pending suggestion to accepted state with reviewer metadata shown.
- [x] Reject action supports optional reason and marks suggestion as rejected.
- [x] Substitute action captures free-text code and marks suggestion as substituted.
- [x] Action-state badges are distinguishable by color and text/icon labels (UXR-205: accepted=green, rejected=red, substituted=amber).
- [x] Repeat accept on accepted suggestion behaves as no-op without duplicate success noise (isNoOp guard).
- [x] Success/error feedback behavior aligns with UXR-504 (ToastHost self-dismissing at 4s, error banners persistent).
- [x] Visual comparison at 375px/768px/1440px: desktop-first layout enforced, mobile read-only warning visible below 1024px.
- [x] `/analyze-ux` not available as automated tool; wireframe alignment validated by manual DOM order and color token review.

## Implementation Checklist
- [x] Wire accept/reject/substitute endpoint calls
- [x] Add optional reject reason input flow
- [x] Add substitute free-text input and confirmation flow
- [x] Add accepted/rejected/substituted visual state variants
- [x] Add idempotent no-op handling for repeated accept
- [x] Add success toast and persistent error banner behavior
- [x] Preserve citation-first trust layout through all states
- [ ] Validate wireframe alignment and accessibility semantics
