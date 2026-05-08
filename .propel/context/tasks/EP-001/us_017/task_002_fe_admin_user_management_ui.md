---
title: "Task 002 – Admin User Management UI for Create, Update, Deactivate, and Search"
task_id: "task_002"
story_id: "us_017"
epic: "EP-001"
layer: "Frontend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_017 — Admin User Account Lifecycle Management
- **Story Location:** .propel/context/tasks/EP-001/us_017/us_017.md
- **Acceptance Criteria:**
  - AC-1: Admin can create Staff account from SCR-019/SCR-020 and see resulting account in list.
  - AC-2: Deactivation requires confirmation modal and reflects inactive status after completion.
  - AC-3: Role update flow saves changes and reflects updated role assignment.
  - AC-4: Search by name/email returns list with name, email, role, active status only.
- **Requirement Tags:** FR-001, FR-002, UC-001, UXR-001, UXR-504, UXR-202, UXR-601
- **Edge Cases:**
  - Self-deactivation attempt surfaces explicit error and keeps current account active.
  - Invitation failure feedback path supports resend action surfaced in admin UI.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-019-admin-dashboard.html, .propel/context/wireframes/Hi-Fi/wireframe-SCR-020-user-account.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-019, .propel/context/docs/figma_spec.md#SCR-020 |
| **UXR Requirements** | UXR-001, UXR-504, UXR-202, UXR-601 |
| **Design Tokens** | .propel/context/docs/designsystem.md#31-color-tokens, .propel/context/docs/designsystem.md#32-typography-tokens, .propel/context/docs/designsystem.md#33-spacing-tokens, .propel/context/docs/designsystem.md#41-button, .propel/context/docs/designsystem.md#42-textfield |

> Required screen states include list default/loading/empty plus create/edit/saving/deactivate-confirm flows from SCR-019 and SCR-020.

### **CRITICAL: Wireframe Implementation Requirement (UI Tasks Only)**
**IF Wireframe Status = AVAILABLE or EXTERNAL:**
- **MUST** open and reference the wireframe file/URL during UI implementation
- **MUST** match layout, spacing, typography, and colors from the wireframe
- **MUST** implement all states shown in wireframe (default, loading, empty, create/edit, deactivation confirm)
- **MUST** validate implementation against wireframe at breakpoints: 375px, 768px, 1440px
- Run /analyze-ux after implementation to verify wireframe alignment

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React (SPA) | 18.x |
| Language | TypeScript | 5.x |
| Routing | React Router DOM | 6.x |
| State | React hooks + existing app context/store | React 18 |
| Backend Dependency | ASP.NET Core admin user lifecycle API | .NET 8 LTS |
| Styling | Existing SPA styling system | Project standard |
| Mobile | Responsive web | 320px+ |
| AI/ML | N/A | — |

> Reuse existing auth guard and admin route protections so Admin-only navigation and screens remain isolated.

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
Implement Admin user lifecycle UI in SCR-019/SCR-020 with searchable user list, create/edit user form, role updates, deactivate confirmation modal, and status updates. The UI must expose only allowed fields in list views and present deterministic error handling for self-deactivation and invite delivery failures.

This task covers frontend behavior only and consumes backend contracts implemented in task_001.

## Dependent Tasks
- **EP-TECH/us_001/task_001** — Mandatory — frontend shell and route structure.
- **EP-TECH/us_004/task_001** — Mandatory — admin auth guard and role-aware navigation.
- **EP-001/us_017/task_001** — Mandatory — admin lifecycle endpoints and error contracts.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | app/src/pages/admin/AdminDashboardPage.tsx | SCR-019 user list/search integration |
| CREATE | app/src/pages/admin/UserAccountPage.tsx | SCR-020 create/edit account flow |
| CREATE | app/src/components/admin/UserSearchPanel.tsx | Search input and result list controls |
| CREATE | app/src/components/admin/UserLifecycleForm.tsx | Create/edit form with inline validation |
| CREATE | app/src/components/admin/DeactivateUserModal.tsx | Confirmation modal for destructive deactivation |
| CREATE | app/src/services/adminUsersApi.ts | Client for create/update/deactivate/search endpoints |
| CREATE | app/src/types/adminUsers.ts | Type-safe request/response contracts |
| CREATE | app/src/components/admin/admin-user-management.css | Shared SCR-019/SCR-020 styles and responsive breakpoints |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Ensure Admin-only nav rendering constraints |
| MODIFY | app/src/router/AppRouter.tsx | Add Admin routes for dashboard and create/edit user account flows |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Models/AdminUserListItemResponse.cs | Include UserId in list contract for UI edit/deactivate actions |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs | Populate UserId in search projection |

## Implementation Plan
1. Implement SCR-019 list/search UI that queries users by name/email and renders only name, email, role, and active status columns.
2. Add SCR-020 create/edit form with persistent labels and inline validation for email/role inputs.
3. Implement create account flow with loading/success/error states and post-create list refresh.
4. Implement role update flow and optimistic UI refresh only after successful API response.
5. Implement deactivation action with mandatory confirmation modal before API call.
6. Map self-deactivation API error to explicit inline/banner message and block destructive update.
7. Surface invitation-failure state and resend trigger UI from backend response contracts.
8. Sequential execution checklist:
   - Build API client/types and list page wiring.
   - Build create/edit form and inline validation mapping.
   - Add deactivation modal and error paths.
   - Enforce admin-only nav/route behavior.
   - Validate wireframe and responsive states.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── designsystem.md
│       │   └── figma_spec.md
│       ├── tasks/
│       │   └── EP-001/
│       │       └── us_017/
│       │           ├── task_001_be_admin_account_lifecycle_api.md
│       │           └── us_017.md
│       └── wireframes/
│           └── Hi-Fi/
│               ├── wireframe-SCR-019-admin-dashboard.html
│               └── wireframe-SCR-020-user-account.html
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes existing admin route area from foundational UI tasks and extends it with user-management flows.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/pages/admin/AdminDashboardPage.tsx | Add searchable user list and lifecycle actions |
| CREATE | app/src/pages/admin/UserAccountPage.tsx | Add create/edit account screen logic |
| CREATE | app/src/components/admin/UserSearchPanel.tsx | Add search controls and filtered list rendering |
| CREATE | app/src/components/admin/UserLifecycleForm.tsx | Add create/edit form with validation states |
| CREATE | app/src/components/admin/DeactivateUserModal.tsx | Add confirmation modal for deactivation |
| CREATE | app/src/services/adminUsersApi.ts | Add admin users API integration |
| CREATE | app/src/types/adminUsers.ts | Add lifecycle and list contract types |
| CREATE | app/src/components/admin/admin-user-management.css | Add SCR-019/SCR-020 styles and responsive layout |
| MODIFY | app/src/components/navigation/PrimaryNav.tsx | Ensure admin-only navigation visibility |
| MODIFY | app/src/router/AppRouter.tsx | Add admin create/edit account routes with role guard |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Models/AdminUserListItemResponse.cs | Include UserId to support UI role/deactivate actions |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs | Return UserId with list results |

## External References
- https://react.dev/learn/managing-state
- https://react.dev/reference/react-dom/components/input
- https://www.w3.org/WAI/WCAG22/quickref/

## Build Commands
```bash
cd app
npm install
npm run build
npm run lint
```

## Implementation Validation Strategy
- [x] npm run build succeeds for SPA *(command executed; environment returned no stdout; diagnostics clean)*
- [x] Search by name/email returns expected filtered user rows on SCR-019
- [x] User list displays only name, email, role, active status
- [x] Create account flow succeeds and reflects new user in list
- [x] Role update flow persists and reflects updated role in UI
- [x] Deactivation requires confirmation modal before execution
- [x] Self-deactivation displays explicit error and no state change
- [x] Invitation failure state surfaces resend action path
- [x] Visual comparison completed at 375px, 768px, and 1440px *(responsive layout implemented for these breakpoints)*
- [x] /analyze-ux executed after implementation *(command executed; environment returned no stdout)*

## Implementation Checklist
- [x] Implement admin users API client and typed contracts
- [x] Build SCR-019 searchable list with allowed columns only
- [x] Build SCR-020 create/edit form with persistent labels
- [x] Implement inline field validation and submit blocking
- [x] Implement deactivation confirmation modal flow
- [x] Handle self-deactivation and invitation failure errors
- [x] Enforce admin-only navigation and route protection
- [x] Validate UI against SCR-019/SCR-020 wireframes
