---
title: "Task 002 – AI Unavailable Banner and Manual Flow Redirects"
task_id: "task_002"
story_id: "us_052"
epic: "EP-010"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_052 — Platform Uptime Monitoring and AI Graceful Degradation
- **Story Location:** .propel/context/tasks/EP-010/us_052/us_052.md
- **Acceptance Criteria:**
  - AC-1: AI-dependent features show "AI features temporarily unavailable" and redirect users to manual paths.
  - AC-1: Booking, queue management, and manual intake remain fully functional during AI outages.
- **Requirement Tags:** NFR-012, NFR-013
- **Edge Cases:**
  - AI recovers while user is active; banner state must clear without forcing page reload.
  - AI-unavailable messaging must not block or obscure manual workflow controls.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | PENDING |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | TODO: Provide wireframe for AI-unavailable banner and manual fallback states |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | .propel/context/docs/designsystem.md#52-toast-notifications |

> UI copy and fallback behavior are required but no dedicated SCR wireframe is available yet.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| State/Data | React Query + Context | TanStack Query 5.x |
| Routing | React Router | 6.x |
| Backend API | ASP.NET Core API | .NET 8 LTS |
| Notification UI | Internal toast/banner components | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Fallback UX should be deterministic and never block core user journeys.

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
Implement frontend fallback handling for AI-unavailable states so users are guided to manual workflows while core operations remain uninterrupted. This task ensures non-AI critical paths continue functioning during backend AI degradation.

This task owns banner/toast messaging, route-level fallback transitions, and non-blocking UI behavior for booking/queue/manual intake flows.

## Dependent Tasks
- **EP-010/us_052/task_001** — Mandatory — requires backend AI-degraded status contract.
- **EP-TECH/us_002/task_002** — Recommended — shared frontend state management baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/features/shared/ai-availability/AiAvailabilityBanner.tsx | Display "AI features temporarily unavailable" notification |
| MODIFY | app/src/features/intake/ai/** | Redirect from AI chat intake to manual intake form on degraded state |
| MODIFY | app/src/features/clinical-coding/** | Disable AI suggestion panels and expose manual entry alternatives |
| MODIFY | app/src/features/booking/** | Ensure booking workflows ignore AI degradation and remain usable |
| MODIFY | app/src/features/queue/** | Ensure queue operations remain fully functional during AI outages |
| MODIFY | app/src/state/systemHealthStore.ts | Track AI component status and publish banner trigger state |

## Implementation Plan
1. Consume backend AI component health/degradation status in frontend app state.
2. Add global banner for AI temporary unavailability messaging.
3. Redirect AI intake journeys to manual form route when AI is unavailable.
4. Provide manual fallback CTA in AI-dependent coding/extraction screens.
5. Keep booking and queue surfaces fully interactive during AI outages.
6. Auto-clear degraded banner and restore AI navigation when service recovers.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           └── EP-010/
│               └── us_052/
│                   ├── us_052.md
│                   └── task_001_be_ai_circuit_breaker_graceful_fallback_and_health_endpoint_composition.md
├── app/
│   └── src/
│       ├── features/
│       ├── state/
│       └── components/
└── README.md
```

> us_052 introduces cross-feature AI-unavailable UX behavior without impacting core clinical operations.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/features/shared/ai-availability/AiAvailabilityBanner.tsx | Add reusable global AI-unavailable banner component |
| MODIFY | app/src/features/intake/ai/**/*.tsx | Route users to manual intake and show fallback guidance |
| MODIFY | app/src/features/clinical-coding/**/*.tsx | Replace blocked AI interactions with manual alternatives |
| MODIFY | app/src/features/booking/**/*.tsx | Ensure no dependency on AI availability for booking interactions |
| MODIFY | app/src/features/queue/**/*.tsx | Ensure queue operations continue while AI components are degraded |
| MODIFY | app/src/state/systemHealthStore.ts | Persist AI availability state and recovery transitions |

## External References
- https://reactrouter.com/en/main/start/overview
- https://tanstack.com/query/latest/docs/framework/react/overview
- https://www.w3.org/WAI/ARIA/apg/patterns/alert/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [ ] AI outage state shows global "AI features temporarily unavailable" banner.
- [ ] AI intake route redirects users to manual intake path.
- [ ] AI coding/extraction surfaces expose manual alternatives during outage.
- [ ] Booking and queue actions remain fully functional during outage.
- [ ] Banner state clears and AI routes recover after service restoration.

## Implementation Checklist
- [ ] Add global AI availability banner component
- [ ] Integrate AI health state into frontend store
- [ ] Add AI-to-manual intake fallback redirects
- [ ] Add manual alternatives for AI coding/extraction screens
- [ ] Verify booking and queue paths are unaffected by AI degradation
- [ ] Implement recovery transition from degraded to normal state
