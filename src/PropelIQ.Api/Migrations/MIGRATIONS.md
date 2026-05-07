# EF Core Migration Governance

This file codifies the backward-compatibility rules that every developer **must** follow when creating or reviewing an EF Core migration for PropelIQ (AC-3, NFR-021, DR-014).

---

## Naming Convention

All migrations must follow the pattern:

```
<YYYYMMDD>_<PascalCaseDescription>
```

**Examples:**

| Correct | Incorrect |
|---------|-----------|
| `20260506_AddAppointmentTable` | `AddAppointmentTable` |
| `20260510_IndexProviderSlots` | `add-index` |
| `20260515_BackfillPatientTimezone` | `Migration1` |

The date prefix ensures EF Core applies migrations in chronological order regardless of merge order and makes the migration history human-readable via `dotnet ef migrations list`.

---

## Creating a Migration

```bash
dotnet ef migrations add <YYYYMMDD_PascalCaseDescription> --project src/PropelIQ.Api
```

After generating the migration file, **review the `Up()` and `Down()` methods** against the checklist below before committing.

---

## Forbidden Operations (AC-3 — Never in a Single Migration)

The following operations will break the prior deployed version of the application and are **forbidden** in any migration that deploys while the old version is still running:

| Operation | Risk | Safe Alternative |
|-----------|------|-----------------|
| `DROP COLUMN` | Old version still reads/writes the column → runtime error | Mark column `[Obsolete]`, set `IsRequired(false)` for one full release cycle; drop in the **next** release |
| `RENAME COLUMN` without alias | Old version references the old name → `column not found` error | Add new column → data-copy migration → keep old column for one release → drop in next release |
| `ALTER COLUMN … NOT NULL` on existing table without `DEFAULT` | Fails on rows that have `NULL` in that column | Phase 1: Add nullable column. Phase 2: Backfill data. Phase 3: Add `NOT NULL` constraint |
| `DROP TABLE` with active readers | Old version still queries the table → runtime error | Confirm no code references the table in the current deployed version before dropping |
| `DROP INDEX` referenced by active queries | Query planner falls back; may cause full-table scans mid-deployment | Keep index until old version is fully retired |

---

## Allowed Operations (Safe for Zero-Downtime Deployment)

| Operation | Notes |
|-----------|-------|
| `ADD COLUMN` (nullable or with `DEFAULT`) | New version reads it; old version ignores unknown columns — safe |
| `CREATE TABLE` | Old version does not query new tables — safe |
| `CREATE INDEX CONCURRENTLY` | Non-blocking on PostgreSQL 16; does not lock the table during build |
| `DROP TABLE` | Only if confirmed: no deployed version references the table |
| Seed data `INSERT` with `ON CONFLICT DO NOTHING` | Idempotent — safe to re-run |

---

## Review Process

Every migration PR **must** include:

1. A diff of `Up()` and `Down()` reviewed against the Forbidden Operations list above.
2. Confirmation that `Down()` correctly reverses `Up()` (EF Core scaffold is not always correct for complex operations).
3. Confirmation that `dotnet ef migrations list` shows the new migration as **Pending** in a local environment.
4. The migration applied successfully against a local PostgreSQL 16 database with `dotnet ef database update`.

---

## Rollback Guide

EF Core does **not** auto-rollback partial migrations in all cases. Always test rollback in staging before production.

### Roll back to a specific migration

```bash
dotnet ef database update <PreviousMigrationName> --project src/PropelIQ.Api
```

**Example** — undo `AddSecurityAuditLog`:

```bash
dotnet ef database update AddIdentityAndRefreshTokens --project src/PropelIQ.Api
```

### Remove the latest migration (before it is applied to any database)

```bash
dotnet ef migrations remove --project src/PropelIQ.Api
```

> **Warning:** Never remove a migration that has already been applied to a shared environment (staging, production). Use a revert migration instead.

---

## Migration History (as of us_005)

| Order | Migration Name | Story | Description |
|-------|---------------|-------|-------------|
| 1 | `InitialCreate` | us_003/task_001 | PropelIQDbContext baseline + pgvector extension |
| 2 | `AddIdentityAndRefreshTokens` | us_004/task_001 | ASP.NET Core Identity tables + RefreshToken |
| 3 | `AddSecurityAuditLog` | us_004/task_002 | SecurityAuditLogs insert-only audit table |

Run `dotnet ef migrations list --project src/PropelIQ.Api` to confirm all entries are shown as applied (`[X]`).

---

## Startup Auto-Apply

`MigrationService` (`Infrastructure/Data/MigrationService.cs`) applies all pending migrations automatically at startup via `Database.MigrateAsync()`, before the HTTP server accepts requests.

- On success: Serilog emits `INFO: "EF Core migrations: all pending migrations applied successfully."`
- On failure: Serilog emits `ERROR` with the exception and the application **halts** (fail-fast).

This means `dotnet ef database update` is only needed for local development rollbacks, not for normal deployments.
