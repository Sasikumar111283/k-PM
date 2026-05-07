---
title: "Task 002 – SCR-023 Agreement Dashboard and SCR-018 Confidence Visibility"
task_id: "task_002"
story_id: "us_045"
epic: "EP-008"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_045 — AI-Human Agreement Rate Tracking and Admin Reporting
- **Story Location:** .propel/context/tasks/EP-008/us_045/us_045.md
- **Acceptance Criteria:**
  - AC-3: On SCR-023 load, render overall agreement rate, by-provider/staff rate, action breakdown, and recently rejected-code table.
  - AC-4: If aggregate agreement is below 98%, render threshold-breach state with color plus text label (not color alone).
  - AC-5: On SCR-018 confidence display, show both color-coded confidence bar and always-visible numeric percentage.
- **Requirement Tags:** FR-042, UXR-404, UXR-205
- **Edge Cases:**
  - No finalized-session data must render clear no-data state without fake percentages.
  - Same-code substitution still appears in substituted bucket (not accepted) in dashboard breakdown.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-023-ai-report.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-023, .propel/context/docs/figma_spec.md#SCR-018 |
| **UXR Requirements** | UXR-404, UXR-205 |
| **Design Tokens** | .propel/context/docs/designsystem.md#45-confidence-bar-uxr-404, .propel/context/docs/designsystem.md#47-code-suggestion-card-trust-first--scr-018-uxr-103 |

> Keep existing trust-first SCR-018 card flow and add persistent confidence percentage visibility.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, hover, no-data)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + dashboard/staff context | React 18 |
| Backend Dependency | ASP.NET Core agreement reporting endpoints | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |

> Metric severity and confidence states must always include text labels for accessibility.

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
Implement SCR-023 agreement-rate dashboard rendering and update SCR-018 confidence presentation so percentage values are always visible next to confidence bars. The dashboard must consume backend aggregate metrics and show clear threshold-breach semantics when overall agreement drops below target.

This task owns admin report UI composition, threshold-state visuals with label text, and confidence indicator visibility updates for code verification cards.

## Dependent Tasks
- **EP-008/us_045/task_001** — Mandatory — requires agreement report API contracts and aggregate data projections.
- **EP-008/us_044/task_002** — Mandatory — requires SCR-018 review-action baseline and card-state rendering.
- **EP-008/us_043/task_002** — Recommended — reuses trust-first SCR-018 component structure.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/admin/AiAgreementReportPage.tsx | Render SCR-023 aggregate cards, breakdowns, and rejected-code table |
| CREATE | app/src/components/admin/AgreementRateMetricCard.tsx | Render target metric with threshold state label + color semantics |
| CREATE | app/src/components/admin/RejectedCodeReviewTable.tsx | Render recently rejected codes for model-review workflow |
| MODIFY | app/src/services/clinicalCodeSuggestionApi.ts | Add SCR-023 agreement dashboard API calls |
| MODIFY | app/src/types/clinicalCodeSuggestion.ts | Add dashboard aggregate/by-provider/breakdown types |
| MODIFY | app/src/components/code-review/ConfidenceBar.tsx | Ensure always-visible numeric confidence percentage beside bar |
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Use updated confidence component contract for SCR-018 cards |
| MODIFY | app/src/routes/AppRoutes.tsx | Register SCR-023 admin route and permission gating |

## Implementation Plan
1. Add frontend API integration for SCR-023 aggregate, by-provider/staff, breakdown, and rejected-code datasets.
2. Implement SCR-023 loading/default/no-data states from wireframe with desktop-first behavior.
3. Build aggregate metric card that maps backend threshold state to visual severity plus explicit text label.
4. Render provider/staff agreement slices and action breakdown cards from normalized response models.
5. Render recently rejected-code table with deterministic empty and loading states.
6. Update confidence bar component in SCR-018 to always show numeric percentage adjacent to color bar.
7. Ensure confidence and threshold states satisfy color-plus-text accessibility semantics.
8. Add route registration and role-gated access for admin-only SCR-023 navigation.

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
│       │       │   └── task_002_fe_scr018_trust_first_citation_layout_and_loading_states.md
│       │       ├── us_044/
│       │       │   └── task_002_fe_scr018_review_actions_and_substitute_interaction_states.md
│       │       └── us_045/
│       │           ├── us_045.md
│       │           └── task_001_be_agreement_rate_session_aggregation_and_admin_report_projection.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-023-ai-report.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Scope adds SCR-023 report experience and SCR-018 confidence visibility enhancement without redesigning existing verification interaction order.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/admin/AiAgreementReportPage.tsx | Implement SCR-023 report dashboard page |
| CREATE | app/src/components/admin/AgreementRateMetricCard.tsx | Implement threshold-aware agreement metric card |
| CREATE | app/src/components/admin/RejectedCodeReviewTable.tsx | Implement recent rejected-code report table |
| MODIFY | app/src/services/clinicalCodeSuggestionApi.ts | Add agreement dashboard request methods |
| MODIFY | app/src/types/clinicalCodeSuggestion.ts | Add agreement report response models |
| MODIFY | app/src/components/code-review/ConfidenceBar.tsx | Force visible confidence numeric percentage |
| MODIFY | app/src/pages/staff/CodeVerificationPage.tsx | Integrate updated confidence display behavior |
| MODIFY | app/src/routes/AppRoutes.tsx | Add SCR-023 admin route |

## External References
- https://react.dev/learn/rendering-lists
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
- [ ] SCR-023 shows aggregate agreement metric, by-provider/staff views, action breakdown, and recent rejected-code table.
- [ ] Aggregate metric below 98% renders color + text label indicator.
- [ ] SCR-023 no-data state renders when no finalized sessions exist.
- [ ] SCR-018 confidence bars always show numeric percentage beside color bar.
- [ ] Confidence and threshold indicators remain accessible with non-color cues.
- [ ] Visual comparison completed at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Add SCR-023 agreement dashboard API integration
- [ ] Implement SCR-023 loading/default/no-data states
- [ ] Implement threshold-aware aggregate metric card
- [ ] Implement provider/staff and action-breakdown sections
- [ ] Implement recent rejected-code table component
- [ ] Update SCR-018 confidence bar to always show numeric percentage
- [ ] Validate color-plus-text accessibility semantics
- [ ] Add admin route registration and permission guard
