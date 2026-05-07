---
title: "Task 002 – AuditLog Immutability Permissions and Query Indexes"
task_id: "task_002"
story_id: "us_050"
epic: "EP-010"
layer: "Database"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-07"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_050 — PHI Access Audit Logging for Staff and Admin Actions
- **Story Location:** .propel/context/tasks/EP-010/us_050/us_050.md
- **Acceptance Criteria:**
  - AC-3: PostgreSQL rejects any `UPDATE` or `DELETE` against `AuditLogs` by application role.
  - AC-5: Audit records support paginated, filterable, searchable retrieval for SCR-022.
- **Requirement Tags:** FR-005, FR-043, FR-044, NFR-010
- **Edge Cases:**
  - Audit rows must never be cascade-deleted due to referenced entity deletion.
  - Retention policy supports immutable records for 6 years without blocking filtered query performance.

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

> Database immutability and query tuning task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Database | PostgreSQL | 16.x |
| Migration Tooling | EF Core Migrations + SQL scripts | EF Core 8 |
| Backend Consumer | ASP.NET Core API | .NET 8 LTS |
| ORM | EF Core + Npgsql | EF Core 8 |
| Frontend Consumer | React SPA (SCR-022) | 18.x |
| AI/ML | N/A | N/A |
| Mobile | N/A | N/A |

> Audit table permissions must enforce immutability independently of application logic.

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
Harden the `AuditLogs` table with strict append-only database permissions and optimize query paths required by the admin audit viewer. This task ensures immutability is guaranteed at the database layer and retrieval remains performant for filtered/paginated access.

This task owns role grants/revokes, optional immutability trigger guard, retention-safe indexing, and query-shape support for date range, role, action, and entity-id search.

## Dependent Tasks
- **EP-DATA-II/us_010/task_001** — Mandatory — baseline AuditLog table and role provisioning.
- **EP-010/us_050/task_001** — Recommended — backend middleware emits events consumed by this schema.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | db/migrations/*_auditlog_immutability.sql | Add REVOKE UPDATE/DELETE and INSERT-only grants for app role |
| MODIFY | db/migrations/*_auditlog_guardrail_trigger.sql | Add optional trigger to block UPDATE/DELETE with explicit error |
| MODIFY | db/migrations/*_auditlog_indexes.sql | Add indexes for timestamp, actor role, action, and entity id queries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/Configurations/AuditLogConfiguration.cs | Confirm no FK cascade path on `EntityId` and append-only mapping |
| MODIFY | docs/runbooks/audit-log-retention.md | Define 6-year retention and immutable archival policy |

## Implementation Plan
1. Revoke `UPDATE` and `DELETE` privileges on `AuditLogs` from runtime application DB role.
2. Ensure only `INSERT` and `SELECT` permissions remain for application access.
3. Add guardrail trigger/function to explicitly reject attempted row mutation operations.
4. Validate `EntityId` storage is value-based and not FK-cascade dependent.
5. Add query indexes for `(Timestamp DESC)`, `(ActorRole, Action)`, and `(EntityId)` lookup patterns.
6. Validate query plans for SCR-022 filter combinations.
7. Document 6-year retention and immutable archival process.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       └── tasks/
│           ├── EP-DATA-II/
│           │   └── us_010/
│           └── EP-010/
│               └── us_050/
│                   ├── us_050.md
│                   └── task_001_be_phi_access_audit_middleware_and_staff_action_instrumentation.md
├── db/
│   └── migrations/
├── src/
│   └── PropelIQ.Api/
│       └── Infrastructure/
└── docs/
    └── runbooks/
```

> us_050 requires immutable enforcement in PostgreSQL, not only in application code.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | db/migrations/*_auditlog_immutability.sql | Enforce INSERT-only permission model for runtime role |
| MODIFY | db/migrations/*_auditlog_guardrail_trigger.sql | Block UPDATE/DELETE attempts with explicit permission-style error |
| MODIFY | db/migrations/*_auditlog_indexes.sql | Add filter/search indexes for SCR-022 retrieval patterns |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/Configurations/AuditLogConfiguration.cs | Confirm non-cascading value-only entity attribution |
| MODIFY | docs/runbooks/audit-log-retention.md | Capture retention and archival policy aligned to 6-year requirement |

## External References
- https://www.postgresql.org/docs/current/sql-revoke.html
- https://www.postgresql.org/docs/current/sql-grant.html
- https://www.postgresql.org/docs/current/indexes-multicolumn.html

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
```

## Implementation Validation Strategy
- [ ] Migration applies successfully in lower environment.
- [ ] Application role can `INSERT` and `SELECT` from `AuditLogs`.
- [ ] Application role receives permission denied on `UPDATE` and `DELETE` against `AuditLogs`.
- [ ] Attempted mutation through EF Core results in database rejection.
- [ ] Audit log filters by date range, actor role, action type, and entity id use indexes.
- [ ] Retention policy documentation confirms immutable 6-year storage.

## Implementation Checklist
- [ ] Add migration revoking `UPDATE` and `DELETE` on `AuditLogs`
- [ ] Ensure runtime role retains only `INSERT` and read access needed for SCR-022
- [ ] Add immutable guard trigger for mutation attempts
- [ ] Confirm `EntityId` is not FK-cascade bound
- [ ] Add index set for date-range, role/action, and entity-id queries
- [ ] Validate query plans against expected SCR-022 filter patterns
- [ ] Document 6-year immutable retention and archival rules
