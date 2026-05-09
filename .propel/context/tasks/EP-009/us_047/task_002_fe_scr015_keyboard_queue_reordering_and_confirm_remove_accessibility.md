---
title: "Task 002 – SCR-015 Keyboard Queue Reordering and Confirm-Remove Accessibility"
task_id: "task_002"
story_id: "us_047"
epic: "EP-009"
layer: "Frontend"
status: "In Progress"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_047 — Same-Day Queue Management with Keyboard Reordering
- **Story Location:** .propel/context/tasks/EP-009/us_047/us_047.md
- **Acceptance Criteria:**
  - AC-1: SCR-015 displays ordered same-day queue at desktop width with full queue-management functionality.
  - AC-2: Keyboard up/down actions reorder queue items without mouse dependency.
  - AC-3: Queue list uses ARIA listbox-equivalent semantics so screen readers announce item context and reorder changes.
  - AC-4: Remove action requires confirmation modal; dismiss leaves queue unchanged.
- **Requirement Tags:** FR-031, UC-008, UXR-104, UXR-302, UXR-504
- **Edge Cases:**
  - First-item Up and last-item Down should show no-op state without UI desynchronization.
  - Mobile view renders read-only queue summary with "Open on desktop" guidance.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-015-queue.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-015 |
| **UXR Requirements** | UXR-104, UXR-302, UXR-504 |
| **Design Tokens** | .propel/context/docs/designsystem.md#staff-screens--desktop-priority-uxr-302, .propel/context/docs/designsystem.md#accessibility--wcag-22-aa-minimum, .propel/context/docs/designsystem.md#52-toast-notifications |

> Preserve existing staff queue styling while adding keyboard and ARIA-first interaction behavior.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, empty, reorder, remove confirm)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run `/analyze-ux` after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + staff queue context | React 18 |
| Backend Dependency | ASP.NET Core queue management endpoints | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web (desktop-first) | 320px+ |

> Queue interactions must be keyboard-first capable and screen-reader friendly.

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
Implement SCR-015 queue-management UI behavior for keyboard-based reordering and explicit confirm-before-remove flow with accessibility-compliant ARIA semantics. The screen must remain fully functional on desktop and provide a read-only guidance state on mobile.

This task owns listbox keyboard interactions, ARIA announcements, remove confirmation modal behavior, and responsive desktop-first/read-only-mobile queue rendering.

## Dependent Tasks
- **EP-009/us_047/task_001** — Mandatory — requires queue ordered list/reorder/remove APIs and audit-backed persistence.
- **EP-009/us_046/task_002** — Recommended — aligns with staff flow patterns and queue-refresh behavior.
- **EP-TECH/us_004/task_001** — Mandatory — requires Staff role route/access context.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/pages/staff/SameDayQueuePage.tsx | Implement SCR-015 page states and keyboard interaction wiring |
| CREATE | app/src/components/queue/KeyboardReorderListbox.tsx | ARIA listbox queue component with arrow-key reorder behavior |
| CREATE | app/src/components/queue/QueueRemoveConfirmModal.tsx | Explicit confirmation modal for queue remove action |
| MODIFY | app/src/services/staffQueueApi.ts | Add queue list/reorder/remove API calls |
| MODIFY | app/src/types/staffQueue.ts | Add queue position delta and reorder response models |
| MODIFY | app/src/context/StaffQueueContext.tsx | Manage optimistic reorder updates and rollback on failure |
| MODIFY | app/src/routes/AppRoutes.tsx | Register SCR-015 staff route and mobile read-only behavior |
| MODIFY | app/src/components/common/ToastHost.tsx | Surface reorder/remove success toasts and persistent errors per UXR-504 |

## Implementation Plan
1. Build SCR-015 page states from wireframe: default, loading, empty, reorder, remove confirm.
2. Implement ARIA listbox queue component with keyboard focus management and arrow-key handlers.
3. Bind Up/Down key actions to reorder API calls with optimistic UI and rollback on error.
4. Implement boundary no-op behavior for first/last positions with non-disruptive feedback.
5. Add remove action flow with explicit confirmation modal and cancel-safe dismiss behavior.
6. Add live-region or equivalent announcement behavior for reorder position changes.
7. Implement desktop-first functional mode and mobile read-only guidance mode.
8. Ensure toast/error semantics align with UXR-504 for success and persistent failure visibility.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   └── EP-009/
│       │       ├── us_046/
│       │       │   ├── us_046.md
│       │       │   ├── task_001_be_staff_walkin_booking_rbac_and_optional_account_transaction_flow.md
│       │       │   └── task_002_fe_scr014_walkin_booking_form_link_or_create_and_access_feedback.md
│       │       └── us_047/
│       │           ├── us_047.md
│       │           └── task_001_be_same_day_queue_reorder_remove_rules_and_audit_events.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-015-queue.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Scope is constrained to SCR-015 queue management interactions and accessibility requirements.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/pages/staff/SameDayQueuePage.tsx | Add SCR-015 queue page with desktop/mobile state handling |
| CREATE | app/src/components/queue/KeyboardReorderListbox.tsx | Add ARIA listbox keyboard reorder component |
| CREATE | app/src/components/queue/QueueRemoveConfirmModal.tsx | Add remove-confirm modal component |
| MODIFY | app/src/services/staffQueueApi.ts | Add queue list/reorder/remove calls |
| MODIFY | app/src/types/staffQueue.ts | Add queue interaction response typing |
| MODIFY | app/src/context/StaffQueueContext.tsx | Add reorder state management and rollback logic |
| MODIFY | app/src/routes/AppRoutes.tsx | Register SCR-015 route and mobile fallback behavior |
| MODIFY | app/src/components/common/ToastHost.tsx | Add feedback behavior for queue actions |

## External References
- https://react.dev/learn/responding-to-events
- https://www.w3.org/WAI/ARIA/apg/patterns/listbox/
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
- [ ] SCR-015 shows ordered queue list with required fields at desktop width.
- [ ] Up/Down arrow keys reorder focused queue item without mouse use.
- [ ] Queue list uses listbox-equivalent ARIA semantics and announces reorder context.
- [ ] Remove action requires modal confirmation; cancel leaves queue unchanged.
- [ ] First-up and last-down actions remain no-op without unintended movement.
- [ ] Mobile view renders read-only summary with "Open on desktop" guidance.
- [ ] Success and error feedback align with UXR-504 behaviors.
- [ ] Visual comparison completed at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [x] Build SCR-015 state container and wireframe-aligned layout
- [x] Implement ARIA listbox keyboard reorder component
- [x] Implement Up/Down API-bound reorder interactions
- [x] Add boundary no-op handling and user feedback
- [x] Implement confirm-before-remove modal flow
- [x] Add live region announcements for reorder updates
- [x] Implement desktop functional mode and mobile read-only mode
- [x] Add queue action toast/error feedback semantics
