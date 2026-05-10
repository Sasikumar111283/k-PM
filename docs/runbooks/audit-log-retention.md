# Audit Log Retention Runbook

## Purpose

Define retention, archival, and immutability controls for `AuditLogs` to satisfy a minimum 6-year compliance retention window.

## Scope

- Table: `AuditLogs`
- Environment: all production and non-production databases
- Consumers: API runtime role (`audit_writer`), SCR-022 admin audit viewer

## Retention Policy

- Minimum retention: 6 years from `Timestamp`.
- Records are append-only: no `UPDATE`, `DELETE`, or `TRUNCATE` by runtime role.
- Expired records are archived, not mutated in-place.

## Immutability Controls

- DB permissions:
  - `audit_writer`: `SELECT`, `INSERT`
  - `audit_writer`: no `UPDATE`, `DELETE`, `TRUNCATE`
- Trigger guardrails reject mutation attempts with PostgreSQL error code `42501`.
- `EntityId` is stored as value-only text and has no foreign key cascade path.

## Index Strategy (SCR-022)

- `IX_AuditLogs_Timestamp_Desc` for date-range pagination.
- `IX_AuditLogs_ActorRole_Action_Timestamp` for role/action/date filters.
- `IX_AuditLogs_EntityId_Timestamp` for entity lookup with date ordering.

## Archival Procedure

1. Identify records older than 6 years by `Timestamp`.
2. Export to immutable storage (WORM-capable object storage or write-once archive volume).
3. Store signed checksum manifest alongside archive payload.
4. Validate archive readability and checksum integrity.
5. Only after archive verification, perform controlled purge with compliance approval.

## Verification Queries

```sql
-- Verify role permissions
SELECT grantee, privilege_type
FROM information_schema.role_table_grants
WHERE table_name = 'AuditLogs'
  AND grantee = 'audit_writer'
ORDER BY privilege_type;

-- Verify mutation guard triggers
SELECT trigger_name, event_manipulation
FROM information_schema.triggers
WHERE event_object_table = 'AuditLogs'
ORDER BY trigger_name;

-- Verify indexes
SELECT indexname, indexdef
FROM pg_indexes
WHERE tablename = 'AuditLogs'
ORDER BY indexname;
```

## Incident Handling

- If mutation is attempted and rejected, treat as security/compliance event.
- Capture actor context from app logs and audit trail.
- Open incident ticket and retain evidence according to security response policy.
