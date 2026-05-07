---
title: "Task 002 – Staff Alert and Manual Coding Fallback Indicators"
task_id: "task_002"
story_id: "us_040"
epic: "EP-007"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_040 — AI Pipeline Circuit Breaker and Manual Fallback
- **Story Location:** .propel/context/tasks/EP-007/us_040/us_040.md
- **Acceptance Criteria:**
  - AC-1: Staff dashboard (SCR-013) shows persistent alert `AI Pipeline Unavailable — Manual Coding Active` when circuit opens.
  - AC-2: SCR-017 and code panel surfaces `Manual Coding Required` indicator with CTA and no raw technical errors.
  - AC-3: New queued documents remain visible as queued while fallback mode is active.
  - AC-4: UI reflects breaker transition states (open, half-open recovery, closed) based on backend state.
- **Requirement Tags:** AIR-O02, NFR-017, UXR-603
- **Edge Cases:**
  - Alert persists until explicit acknowledgment and never auto-dismisses.
  - If breaker state is restored after restart, UI rehydrates from persisted state and shows correct fallback banners on first load.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-013-staff-dashboard.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-013, .propel/context/docs/figma_spec.md#SCR-017 |
| **UXR Requirements** | UXR-603, UXR-302, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md#411-alert-banner, .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#41-button |

> Friendly fallback messaging is mandatory; raw errors and stack traces must remain operational logs only.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe and fallback-state variants
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + ops status context | React 18 |
| Backend Dependency | ASP.NET Core circuit-state APIs | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |
| AI/ML | N/A | — |

> Operational degradation cues should be highly visible but non-blocking for manual workflows.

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
Implement staff-facing circuit-breaker UX across dashboard and 360/code surfaces so operational degradation is immediately visible, manual coding is clearly activated, and users can continue work without AI pipeline blocking. The UI must reflect persistent breaker state from backend APIs, provide explicit acknowledgment actions, and avoid exposing raw technical failures.

This task consumes backend circuit-state endpoints from task_001.

## Dependent Tasks
- **EP-007/us_040/task_001** — Mandatory — circuit breaker state and alert APIs.
- **EP-007/us_038/task_002** — Recommended — existing SCR-017 layout and state-management patterns.
- **EP-TECH/us_001/task_001** — Mandatory — authenticated Staff shell and routing.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/staff/StaffDashboardPage.tsx | Render persistent AI pipeline unavailable alert banner |
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Show manual coding required indicator and CTA |
| CREATE | app/src/services/aiCircuitStatusApi.ts | Fetch and acknowledge/reset circuit state |
| CREATE | app/src/types/aiCircuitStatus.ts | Circuit state, alert, and recovery metadata contracts |
| CREATE | app/src/components/ops/AiPipelineAlertBanner.tsx | Persistent degradation alert component |
| CREATE | app/src/components/ops/ManualCodingRequiredCard.tsx | Fallback-mode CTA card for code entry screens |
| MODIFY | app/src/context/Patient360Context.tsx | Track circuit state and fallback mode status |
| MODIFY | app/src/components/common/InlineAlert.tsx | Friendly fallback copy variant without raw error details |

## Implementation Plan
1. Add circuit-state API client and context hooks shared across staff dashboard and patient review screens.
2. Render persistent dashboard alert when circuit is open with explicit acknowledgment action.
3. Render `Manual Coding Required` indicator and CTA on SCR-017/code panel when circuit is open.
4. Keep queued document status visible so staff understands work is retained, not lost.
5. Add UI handling for half-open recovery state and close transition.
6. Ensure alert copy remains user-friendly and excludes technical stack traces.
7. Preserve desktop-first layout while maintaining readable fallback cues on smaller viewports.
8. Keep alert dismissal tied only to explicit user action and backend acknowledgment state.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-007/
│       │       └── us_040/
│       │           ├── task_001_be_ai_circuit_breaker_state_machine_and_queue_pause_resume.md
│       │           └── us_040.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-013-staff-dashboard.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes code panel route already exists and this story adds operational fallback indicators and acknowledgment controls.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/staff/StaffDashboardPage.tsx | Add persistent AI pipeline unavailable alert |
| MODIFY | app/src/pages/staff/Patient360Page.tsx | Add manual coding required indicator and CTA |
| CREATE | app/src/services/aiCircuitStatusApi.ts | Add circuit status and acknowledge/reset API client |
| CREATE | app/src/types/aiCircuitStatus.ts | Define circuit status contracts |
| CREATE | app/src/components/ops/AiPipelineAlertBanner.tsx | Add persistent fallback alert banner |
| CREATE | app/src/components/ops/ManualCodingRequiredCard.tsx | Add manual fallback CTA component |
| MODIFY | app/src/context/Patient360Context.tsx | Store circuit status and fallback state |
| MODIFY | app/src/components/common/InlineAlert.tsx | Add friendly manual-fallback messaging variant |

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
- [ ] SCR-013 shows persistent `AI Pipeline Unavailable — Manual Coding Active` banner when circuit is open
- [ ] SCR-017/code panel shows `Manual Coding Required` indicator and CTA during open state
- [ ] Alert text remains friendly with no raw stack traces or error codes
- [ ] Queued documents continue to appear as queued during fallback mode
- [ ] Half-open and closed transitions are reflected correctly after backend state changes
- [ ] Alert remains until explicit acknowledgment
- [ ] Visual comparison completed at 375px, 768px, and 1440px
- [ ] /analyze-ux executed after implementation

## Implementation Checklist
- [ ] Add circuit status API client and type contracts
- [ ] Add persistent staff dashboard degradation alert
- [ ] Add manual coding required indicator and CTA on review screens
- [ ] Reflect queued-document retained state in fallback mode
- [ ] Add half-open and closed transition UI handling
- [ ] Enforce friendly, non-technical user copy
- [ ] Keep dismissal/acknowledgment explicit and state-driven
- [ ] Validate wireframe alignment and responsive behavior
