---
title: "Task 001 – PHI Access Audit Middleware and Staff Action Instrumentation"
task_id: "task_001"
story_id: "us_050"
epic: "EP-010"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_050 — PHI Access Audit Logging for Staff and Admin Actions
- **Story Location:** .propel/context/tasks/EP-010/us_050/us_050.md
- **Acceptance Criteria:**
  - AC-1: Middleware writes audit entry for all PHI view/create/update actions before response returns.
  - AC-2: Staff/Admin actions on appointments, queues, and clinical records always emit specific action audit entries.
  - AC-4: If audit write fails, API request is rejected with HTTP 500 (fail closed).
- **Requirement Tags:** FR-005, FR-043, FR-044, NFR-010
- **Edge Cases:**
  - Resolve real client IP from trusted `X-Forwarded-For` handling without allowing spoofed values.
  - Audit entries keep `EntityId` as plain value so deleted entities do not remove compliance evidence.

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

> Backend observability and compliance enforcement task; no UI components are changed.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16.x |
| Security/Identity | ASP.NET Core Identity + JWT | .NET 8 |
| Logging | Serilog | 3.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | N/A |

> Audit enforcement is mandatory for PHI access paths and privileged Staff/Admin actions.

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
Implement fail-closed audit logging in backend request processing so every PHI access and Staff/Admin operational action is captured with actor attribution and context. This task ensures no compliant API flow bypasses audit persistence.

This task owns middleware capture points, event classification, trusted source-IP extraction, and failure semantics when audit persistence is unavailable.

## Dependent Tasks
- **EP-DATA-II/us_010/task_001** — Mandatory — requires append-only AuditLog persistence baseline.
- **EP-009/us_047/task_001** — Recommended — aligns queue action audit semantics (SWAP/DELETE patterns).
- **EP-009/us_048/task_001** — Recommended — aligns CHECKIN audit semantics.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Middleware/AuditLoggingMiddleware.cs | Enforce pre-response audit writes for PHI access paths |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Add action classification and fail-closed error propagation |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Services/* | Ensure Staff/Admin actions emit CHECKIN/SWAP/DELETE action types |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalRecords/Services/* | Ensure PHI view/create/update paths emit mandatory audit entries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Networking/ForwardedHeaderResolver.cs | Validate trusted proxy chain and sanitize `X-Forwarded-For` |
| MODIFY | src/PropelIQ.Api/Program.cs | Configure forwarded headers and middleware order for deterministic auditing |

## Implementation Plan
1. Extend audit middleware to capture PHI access operations and mandatory audit payload fields.
2. Ensure middleware persists audit event before normal response write completes.
3. Add Staff/Admin action classification map for CHECKIN, SWAP, DELETE, and similar action types.
4. Implement trusted forwarded-IP extraction with spoofing protections.
5. Force fail-closed behavior: throw and return HTTP 500 when audit write fails.
6. Ensure entity attribution stores `EntityType` and `EntityId` for all audited actions.
7. Add structured logging for audit write failures without exposing PHI.
8. Document middleware coverage matrix for audited endpoints.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   ├── design.md
│       │   └── models.md
│       └── tasks/
│           ├── EP-DATA-II/
│           │   └── us_010/
│           └── EP-010/
│               └── us_050/
│                   └── us_050.md
├── src/
│   └── PropelIQ.Api/
│       ├── Middleware/
│       ├── Modules/
│       └── Infrastructure/
└── README.md
```

> us_050 extends audit coverage from foundational logging to strict fail-closed enforcement.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Middleware/AuditLoggingMiddleware.cs | Capture mandatory PHI access audit fields before response completion |
| MODIFY | src/PropelIQ.Api/Modules/Audit/AuditLogService.cs | Persist actor/action/entity audit events and throw on write failure |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Services/*.cs | Emit explicit Staff/Admin action audit events |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalRecords/Services/*.cs | Emit PHI access audit entries for view/create/update operations |
| MODIFY | src/PropelIQ.Api/Infrastructure/Networking/ForwardedHeaderResolver.cs | Resolve trusted source IP from sanitized proxy headers |
| MODIFY | src/PropelIQ.Api/Program.cs | Register forwarded-header and audit middleware sequence |

## External References
- https://learn.microsoft.com/aspnet/core/fundamentals/middleware/
- https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer
- https://learn.microsoft.com/ef/core/saving/basic

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for API project.
- [ ] PHI view/create/update requests generate audit entries with all required fields.
- [ ] Staff/Admin queue and appointment actions generate explicit action types (CHECKIN/SWAP/DELETE).
- [ ] Source IP capture uses trusted proxy/header resolution and rejects spoofed header values.
- [ ] Audit write failure causes request failure with HTTP 500.
- [ ] No privileged endpoint path bypasses audit middleware coverage.

## Implementation Checklist
- [ ] Extend audit middleware for mandatory PHI access coverage
- [ ] Persist pre-response audit entries with required attribution fields
- [ ] Add Staff/Admin action-type mapping for operational events
- [ ] Add trusted `X-Forwarded-For` extraction and sanitization logic
- [ ] Enforce fail-closed behavior on audit persistence failures
- [ ] Ensure `EntityType` and `EntityId` attribution for all events
- [ ] Add structured diagnostics for audit failures (without PHI)
- [ ] Document endpoint-level audit coverage matrix
