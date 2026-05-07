---
title: "Task 001 – Shared Form Validation and Field Error Mapping"
task_id: "task_001"
story_id: "us_056"
epic: "EP-011"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_056 — Form Validation and Booking Conflict Error Handling
- **Story Location:** .propel/context/tasks/EP-011/us_056/us_056.md
- **Acceptance Criteria:**
  - AC-1: Invalid form fields show descriptive inline errors immediately beneath the field and block submit until valid.
  - AC-1 Edge Case: Server-side validation errors are mapped back to the specific field instead of only showing a generic banner.
- **Requirement Tags:** UXR-601
- **Edge Cases:**
  - Client-side validation can pass while the server still rejects a field; API validation payloads must map back to field-level UI state.
  - Shared form controls must render validation consistently across registration, login, intake, walk-in booking, reminder configuration, and other form screens.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-001, .propel/context/docs/figma_spec.md#SCR-003, .propel/context/docs/figma_spec.md#SCR-005, .propel/context/docs/figma_spec.md#SCR-009, .propel/context/docs/figma_spec.md#SCR-014, .propel/context/docs/figma_spec.md#SCR-020, .propel/context/docs/figma_spec.md#SCR-021 |
| **UXR Requirements** | UXR-601 |
| **Design Tokens** | .propel/context/docs/designsystem.md |

> Use the slot-search wireframe and the form-screen specs as the baseline for field layout, validation placement, and non-banner error presentation.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router | 6.x |
| Form Handling | Existing form/state validation layer | Current repo baseline |
| Styling | Existing SPA styling system / CSS variables | Current repo baseline |
| Design System | Internal form, spacing, and alert tokens | Current repo baseline |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Validation behavior should be centralized so every form screen inherits the same submit-blocking and error-rendering rules.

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
Centralize inline field-level validation so every form blocks invalid submission and renders descriptive errors beneath the relevant field. This task establishes the shared validation contract used by client-side rules and server-returned field errors.

This task owns shared field wrapper behavior, submit gating, field-state rendering, and mapping API validation responses back to the correct controls.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — React SPA structure and frontend form baseline.
- **EP-002/us_019/task_001** — Recommended — booking form UI baseline for SCR-005 integration.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/components/forms/**/*.tsx | Add shared inline validation rendering and submit gating |
| MODIFY | app/src/components/common/Field*.tsx | Render field-level errors directly beneath invalid inputs |
| MODIFY | app/src/features/patient/**/*.tsx | Adopt shared validation behavior on patient-facing forms |
| MODIFY | app/src/features/staff/**/*.tsx | Adopt shared validation behavior on staff-facing forms |
| MODIFY | app/src/features/admin/**/*.tsx | Adopt shared validation behavior on admin-facing forms |
| MODIFY | app/src/lib/forms/**/*.ts | Map server-returned validation payloads to field error state |

## Implementation Plan
1. Identify the shared form abstraction that owns field registration, submit handling, and error state.
2. Standardize field wrappers to render descriptive inline messages beneath the failing control.
3. Prevent submit dispatch while client-side validation errors exist.
4. Map server validation payloads back to individual fields instead of top-level generic failures.
5. Roll the shared validation behavior through representative patient, staff, and admin forms.
6. Validate field placement, focus, and error-clearing behavior on the impacted screens.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   └── EP-011/
│       │       └── us_056/
│       │           └── us_056.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-005-slot-search.html
├── app/
│   └── src/
│       ├── components/
│       ├── features/
│       └── lib/forms/
└── README.md
```

> us_056 starts with shared validation foundations so route-specific error handling does not fork per screen.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/components/forms/**/*.tsx | Standardize client-side validation and submit-blocking behavior |
| MODIFY | app/src/components/common/Field*.tsx | Render inline error messages beneath invalid fields |
| MODIFY | app/src/features/patient/**/*.tsx | Adopt shared validation behavior on patient forms |
| MODIFY | app/src/features/staff/**/*.tsx | Adopt shared validation behavior on staff forms |
| MODIFY | app/src/features/admin/**/*.tsx | Adopt shared validation behavior on admin forms |
| MODIFY | app/src/lib/forms/**/*.ts | Map server validation responses to field-level UI errors |

## External References
- https://react.dev/learn/sharing-state-between-components
- https://developer.mozilla.org/en-US/docs/Web/Accessibility/ARIA/Reference/Attributes/aria-invalid
- https://developer.mozilla.org/en-US/docs/Web/Accessibility/ARIA/Reference/Attributes/aria-describedby

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds after shared form validation changes.
- [ ] Invalid client-side form fields render inline errors beneath the relevant control.
- [ ] Invalid forms do not submit while field errors remain.
- [ ] Server-side validation responses map back to field-level errors.
- [ ] Representative form screens are visually compared against the available wireframe and screen specs.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Identify and standardize the shared form validation abstraction
- [ ] Render field errors beneath invalid inputs in shared field wrappers
- [ ] Block submit while client-side validation errors exist
- [ ] Map API validation errors to individual form fields
- [ ] Roll shared validation behavior through patient, staff, and admin forms
- [ ] Validate error placement and clearing behavior on representative screens