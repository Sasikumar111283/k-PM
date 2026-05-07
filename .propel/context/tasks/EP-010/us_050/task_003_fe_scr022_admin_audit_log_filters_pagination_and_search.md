---
title: "Task 003 – SCR-022 Admin Audit Log Filters, Pagination, and Search"
task_id: "task_003"
story_id: "us_050"
epic: "EP-010"
layer: "Frontend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_003

## Requirement Reference
- **User Story:** us_050 — PHI Access Audit Logging for Staff and Admin Actions
- **Story Location:** .propel/context/tasks/EP-010/us_050/us_050.md
- **Acceptance Criteria:**
  - AC-5: SCR-022 shows paginated audit entries with filters for date range, actor role, action type, and search by entity ID.
- **Requirement Tags:** FR-043, FR-044, NFR-010, SCR-022, UXR-501, UXR-302
- **Edge Cases:**
  - Empty filter combinations should show explicit empty state rather than blank table.
  - Filter/search query state should remain stable during pagination and browser refresh.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | Yes |
| **Figma URL** | N/A |
| **Wireframe Status** | AVAILABLE |
| **Wireframe Type** | HTML |
| **Wireframe Path/URL** | .propel/context/wireframes/Hi-Fi/wireframe-SCR-022-audit-log.html |
| **Screen Spec** | .propel/context/docs/figma_spec.md#SCR-022 |
| **UXR Requirements** | UXR-501, UXR-302 |
| **Design Tokens** | .propel/context/docs/designsystem.md#47-appointment-card, .propel/context/docs/designsystem.md#52-toast-notifications |

> Use SCR-022 wireframe as implementation baseline and validate desktop-first behavior.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | React SPA | 18.x |
| Language | TypeScript | 5.x |
| State/Data | React Query + Context | TanStack Query 5.x |
| Routing | React Router | 6.x |
| Backend API | ASP.NET Core API | .NET 8 LTS |
| Design System | Internal token set | Current repo baseline |
| Mobile | N/A | N/A |
| AI/ML | N/A | N/A |

> Audit log viewer must be Admin-only and optimized for desktop/tablet surfaces.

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
Implement SCR-022 audit log viewer UI for Admin users with server-backed pagination and filtering controls. The screen must provide fast loading feedback and clear filter/search affordances while preventing broad unfiltered raw-record exposure.

This task owns audit table rendering, filter/search controls, pagination state management, and role-gated route behavior.

## Dependent Tasks
- **EP-010/us_050/task_001** — Mandatory — backend must expose audited event records.
- **EP-010/us_050/task_002** — Mandatory — database query support and immutability controls required.
- **EP-TECH/us_004/task_001** — Mandatory — role-based route and token guard baseline.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | app/src/features/admin/audit-log/AuditLogPage.tsx | SCR-022 page shell and layout |
| CREATE | app/src/features/admin/audit-log/components/AuditLogFilterBar.tsx | Date range, role, action, entity ID filters |
| CREATE | app/src/features/admin/audit-log/components/AuditLogTable.tsx | Paginated audit table and empty/loading states |
| MODIFY | app/src/features/admin/api/auditLogApi.ts | Add filtered and paginated fetch contract |
| MODIFY | app/src/routes/AdminRoutes.tsx | Register SCR-022 route with Admin-only guard |
| MODIFY | app/src/components/common/LoadingSkeleton.tsx | Support UXR-501 skeleton behavior for table loading |

## Implementation Plan
1. Build SCR-022 route/page structure with Admin-only access guard.
2. Implement filter bar with date range, role, action type, and entity ID search controls.
3. Wire filter/query state to backend API with debounced entity ID search.
4. Implement paginated table with deterministic page controls and total counts.
5. Add loading skeleton display within 200ms for API-backed table regions.
6. Add empty and error states aligned to audit-screen UX expectations.
7. Preserve filter state across pagination and URL query params.
8. Validate desktop-first rendering and tablet fallback behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── figma_spec.md
│       │   └── designsystem.md
│       ├── tasks/
│       │   └── EP-010/
│       │       └── us_050/
│       │           ├── us_050.md
│       │           ├── task_001_be_phi_access_audit_middleware_and_staff_action_instrumentation.md
│       │           └── task_002_db_auditlog_immutability_permissions_and_query_indexes.md
│       └── wireframes/
│           └── Hi-Fi/
│               └── wireframe-SCR-022-audit-log.html
├── app/
│   └── src/
│       ├── features/
│       └── routes/
└── src/
    └── PropelIQ.Api/
```

> us_050 introduces the first dedicated admin audit viewer screen under SCR-022.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | app/src/features/admin/audit-log/AuditLogPage.tsx | Add SCR-022 container with filter and table composition |
| CREATE | app/src/features/admin/audit-log/components/AuditLogFilterBar.tsx | Add controlled filter inputs for date, role, action, and entity search |
| CREATE | app/src/features/admin/audit-log/components/AuditLogTable.tsx | Add paginated table with loading, empty, and filtered states |
| MODIFY | app/src/features/admin/api/auditLogApi.ts | Add API client methods for paginated/filterable audit retrieval |
| MODIFY | app/src/routes/AdminRoutes.tsx | Register Admin-only SCR-022 route |
| MODIFY | app/src/components/common/LoadingSkeleton.tsx | Add table skeleton variant for UXR-501 timing behavior |

## External References
- https://tanstack.com/query/latest/docs/framework/react/overview
- https://reactrouter.com/en/main/start/overview
- https://www.w3.org/WAI/ARIA/apg/patterns/table/

## Build Commands
```bash
cd app
npm install
npm run build
```

## Implementation Validation Strategy
- [ ] `npm run build` succeeds for SPA.
- [ ] SCR-022 route is accessible only to Admin role.
- [ ] Audit table supports date-range, actor-role, action-type filters, and entity-id search.
- [ ] Pagination updates table rows and total counts without losing active filters.
- [ ] Loading skeleton appears quickly for data-fetch regions (UXR-501).
- [ ] Empty and error states are readable and actionable.
- [ ] Visual comparison against wireframe completed at 375px, 768px, and 1440px.
- [ ] `/analyze-ux` executed after implementation.

## Implementation Checklist
- [ ] Build Admin-only SCR-022 page shell and route registration
- [ ] Implement filter controls (date range, role, action type, entity ID)
- [ ] Integrate filter state with backend query parameters
- [ ] Implement paginated audit table rendering and controls
- [ ] Add UXR-501 loading skeleton behavior for table fetches
- [ ] Add explicit filtered-empty and error presentation states
- [ ] Preserve filter/search state across pagination and URL refresh
- [ ] Validate SCR-022 wireframe alignment before completion
