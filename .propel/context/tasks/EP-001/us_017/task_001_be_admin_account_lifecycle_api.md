---
title: "Task 001 – Admin Account Lifecycle API and Token Invalidation"
task_id: "task_001"
story_id: "us_017"
epic: "EP-001"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_017 — Admin User Account Lifecycle Management
- **Story Location:** .propel/context/tasks/EP-001/us_017/us_017.md
- **Acceptance Criteria:**
  - AC-1: Admin can create Staff account with active state and invitation dispatch; action is audited as CREATE.
  - AC-2: Admin deactivation sets `IsActive=false`, invalidates refresh tokens, and causes immediate 401 on subsequent requests.
  - AC-3: Role update invalidates existing role-bearing JWT/refresh session and forces re-authentication.
  - AC-4: User search response includes name, email, role, active status only.
- **Requirement Tags:** FR-001, FR-002, UC-001, NFR-007, TR-008
- **Edge Cases:**
  - Prevent self-deactivation for current Admin account.
  - Invitation email failure is logged and recoverable with resend flow.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | No |
| **Figma URL** | N/A |
| **Wireframe Status** | N/A |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | N/A |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | N/A |

> Backend management and security-contract task only; UI behavior is covered by task_002.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Authentication | ASP.NET Core Identity + JWT | .NET 8 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Security | .NET Data Protection API + RBAC policies | .NET 8 |
| Notifications | MailKit SMTP adapter | 4.x |
| Audit | AuditLog persistence | Existing EP-DATA-II artifact |

> Extend existing user/auth modules from us_004 and us_014. Do not create parallel account entities or auth stacks.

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
Implement Admin-only APIs for user lifecycle management: create Staff/Patient accounts, update user roles, deactivate accounts, and search users. The task must enforce RBAC, prevent self-deactivation, invalidate active refresh sessions on deactivation or role change, and emit complete audit entries for all lifecycle actions.

This task owns backend contracts and data/security behavior only. UI list/search/modals are implemented in task_002.

## Dependent Tasks
- **EP-TECH/us_004/task_001** — Mandatory — JWT/RBAC infrastructure and authorization middleware.
- **EP-DATA-I/us_007** — Mandatory — User entity and persistence schema.
- **EP-DATA-II/us_010/task_001** — Mandatory — AuditLog table and writer.
- **EP-001/us_014/task_001** — Recommended — token/session invalidation patterns.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Controllers/AdminUsersController.cs | Add create/update/deactivate/search endpoints |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/AdminCreateUserRequest.cs | Request contract for account creation |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/AdminUpdateUserRequest.cs | Request contract for role/status updates |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/AdminUserListItemResponse.cs | Search/list response with non-PHI fields only |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs | Lifecycle orchestration, token invalidation, email dispatch |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/TokenRevocationService.cs | Revoke refresh/session tokens for deactivated or role-changed users |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/AuditService.cs | Record CREATE/UPDATE/DEACTIVATE actions with source IP |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/JwtService.cs | Add security-stamp claim for immediate token invalidation checks |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/LoginSessionService.cs | Block refresh for inactive accounts |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Enums/AuditAction.cs | Add explicit DEACTIVATE audit action |
| MODIFY | src/PropelIQ.Api/Program.cs | Register Admin policies and service dependencies |

## Implementation Plan
1. Create Admin-only endpoints guarded by role authorization for create, update role, deactivate, and search operations.
2. Implement account-creation flow setting `IsActive=true` by default and sending invitation email with delivery-failure logging.
3. Implement deactivation flow setting `IsActive=false` and revoking active refresh tokens/session identifiers.
4. Implement role-change flow that updates persistent role membership and revokes existing token sessions.
5. Add self-deactivation guard that rejects deactivation when target user is current admin principal.
6. Implement search endpoint filtering by name/email and returning only allowed list fields (name, email, role, active).
7. Emit audit log events for each lifecycle action with actor, action, entity, timestamp, and source IP.
8. Sequential execution checklist:
   - Add request/response contracts and controller routes.
   - Implement lifecycle service and authorization guards.
   - Wire token invalidation on deactivation/role change.
   - Add search projection and data minimization.
   - Verify audit and invitation failure logging.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-001/
│               ├── us_014/
│               │   └── task_001_be_login_rbac_lockout_session.md
│               └── us_017/
│                   └── us_017.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes backend source structure exists from foundational stories and extends existing user/auth modules.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Controllers/AdminUsersController.cs | Add admin user lifecycle endpoints |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/AdminCreateUserRequest.cs | Define account creation payload |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/AdminUpdateUserRequest.cs | Define role/status update payload |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Models/AdminUserListItemResponse.cs | Define minimized list/search result model |
| CREATE | src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs | Implement create/update/deactivate/search orchestration |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/TokenRevocationService.cs | Revoke active sessions on deactivation/role update |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/AuditService.cs | Record lifecycle events |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/JwtService.cs | Embed security-stamp claim for runtime token invalidation |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/LoginSessionService.cs | Deny refresh for inactive users |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Enums/AuditAction.cs | Support explicit deactivate audit action |
| MODIFY | src/PropelIQ.Api/Program.cs | Register service and admin authorization policies |

## External References
- https://learn.microsoft.com/aspnet/core/security/authorization/roles
- https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- https://learn.microsoft.com/aspnet/core/mvc/models/validation

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] dotnet build succeeds for src/PropelIQ.Api
- [x] Admin can create Staff/Patient account and invitation dispatch is triggered
- [x] Deactivated user receives 401 on subsequent API requests
- [x] Role change invalidates existing tokens and forces re-authentication
- [x] Self-deactivation request is blocked with deterministic error response
- [x] Search results expose only name, email, role, and active status
- [x] Audit entries exist for create, update role, and deactivate actions

## Implementation Checklist
- [x] Implement Admin user lifecycle API contracts and endpoints
- [x] Enforce Admin-only authorization and self-deactivation prevention
- [x] Add invitation dispatch and failure logging behavior
- [x] Revoke active sessions on deactivation
- [x] Revoke active sessions on role changes
- [x] Implement user search projection with data minimization
- [x] Emit complete audit records for lifecycle operations
- [x] Build and validate endpoint behavior
