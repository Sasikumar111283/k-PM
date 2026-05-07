---
title: "Task 002 – EF Core 8 Versioned Migrations + Zero-Downtime Deployment Gate"
task_id: "task_002"
story_id: "us_005"
epic: "EP-TECH"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_005 — Hangfire + EF Core Migrations + Zero-Downtime Pipeline
- **Story Location:** .propel/context/tasks/EP-TECH/us_005/us_005.md
- **Acceptance Criteria:**
  - AC-1: Backend starts for the first time → EF Core applies pending migrations in version order → forward-compatible → schema matches current model snapshot → migration result logged at INFO level.
  - AC-3: A new EF Core migration is added → on review it does not drop existing columns, rename columns without aliases, or break the prior schema version — migration must be backward-compatible for at least one prior version.
- **Edge Cases:**
  - Migration fails midway (partial execution) → migration is transactional; database is rolled back to the prior state; deployment is blocked with an error log.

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

> Backend/Database infrastructure task — no user-facing UI involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| ORM | Entity Framework Core | 8.x |
| DB Provider | Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| EF Core CLI | `dotnet ef` (Microsoft.EntityFrameworkCore.Design) | 8.x |
| Database | PostgreSQL | 16 |
| Logging | Serilog | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> `dotnet ef database update` is the migration application mechanism. The application also applies pending migrations automatically at startup via `MigrationService` (see step 5) — this satisfies AC-1 and ensures schema is always up-to-date when deploying to IIS without running a separate `dotnet ef` step in the deployment script.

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
Establish the EF Core 8 migration governance layer (TR-014, DR-014, NFR-021) that guarantees:

1. **Automated migration application at startup** — `MigrationService` (a hosted service) applies pending EF Core migrations on startup, with results logged at INFO level. This satisfies AC-1 without requiring a manual `dotnet ef database update` step in the IIS deployment process.
2. **Transactional migration guarantee** — PostgreSQL wraps each migration in a transaction. On failure, the prior state is restored and a Serilog ERROR is emitted, blocking the application from starting (fail-fast pattern). This satisfies the edge case.
3. **Migration review checklist** — A `MIGRATIONS.md` file in `src/PropelIQ.Api/Migrations/` codifies the backward-compatibility rules (no DROP COLUMN, no RENAME without alias) that every developer must follow when adding a migration (AC-3).
4. **`dotnet ef` workflow documentation** — README section specifying the exact commands for creating, reviewing, applying, and rolling back migrations.
5. **Migration naming convention** — All migration names follow `<YYYYMMDD>_<PascalCaseDescription>` to ensure version ordering is deterministic and human-readable.

> Migrations created by prior tasks (us_003/task_001: `InitialCreate` + pgvector; us_004/task_001: `AddIdentityAndRefreshTokens`; us_004/task_002: `AddSecurityAuditLog`) are already in the migration history. This task does not re-create them — it establishes the startup auto-apply mechanism and governance documentation that governs all future migrations.

## Dependent Tasks
- **us_003/task_001** — Foundational — `PropelIQDbContext`, `Npgsql` provider, and `Microsoft.EntityFrameworkCore.Design` must be installed and configured.
- **us_004/task_001** — Same-chain — Identity + RefreshToken migrations must already exist in the migration history before this task's startup migration service runs.
- **us_004/task_002** — Same-chain — `SecurityAuditLog` migration must exist in history.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/MigrationService.cs` | Backend — Hosted service: applies pending EF Core migrations at startup |
| CREATE | `src/PropelIQ.Api/Migrations/MIGRATIONS.md` | Documentation — Backward-compatibility review checklist for migration authors |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Register `MigrationService` as a hosted service |
| MODIFY | `README.md` | Documentation — `## Database Migrations` section with `dotnet ef` workflow |

## Implementation Plan

1. **Create `MigrationService` hosted service**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Data/MigrationService.cs
   using Microsoft.EntityFrameworkCore;
   using PropelIQ.Api.Infrastructure.Data;

   namespace PropelIQ.Api.Infrastructure.Data;

   public class MigrationService : IHostedService
   {
       private readonly IServiceScopeFactory _scopeFactory;
       private readonly ILogger<MigrationService> _logger;

       public MigrationService(IServiceScopeFactory scopeFactory, ILogger<MigrationService> logger)
       {
           _scopeFactory = scopeFactory;
           _logger = logger;
       }

       public async Task StartAsync(CancellationToken cancellationToken)
       {
           using var scope = _scopeFactory.CreateScope();
           var db = scope.ServiceProvider.GetRequiredService<PropelIQDbContext>();

           try
           {
               var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
               if (pending.Count == 0)
               {
                   _logger.LogInformation("EF Core migrations: schema is up to date. No pending migrations.");
                   return;
               }

               _logger.LogInformation("EF Core migrations: applying {Count} pending migration(s): {Names}",
                   pending.Count, string.Join(", ", pending));

               await db.Database.MigrateAsync(cancellationToken);

               _logger.LogInformation("EF Core migrations: all pending migrations applied successfully.");
           }
           catch (Exception ex)
           {
               _logger.LogError(ex, "EF Core migrations: migration failed. Application startup is aborted.");
               throw; // Fail-fast: re-throw to prevent application from serving requests with stale schema
           }
       }

       public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
   }
   ```
   The `throw` in the `catch` block is intentional — it propagates the exception to the ASP.NET Core host, which logs the failure and terminates the process. This prevents the application from starting with an inconsistent schema (fail-fast, edge case requirement).

2. **Register `MigrationService` in `Program.cs`**
   ```csharp
   // Register before app.Run() — runs at startup before HTTP traffic is served
   builder.Services.AddHostedService<MigrationService>();
   ```
   `IHostedService.StartAsync` is awaited before the application begins handling HTTP requests. Pending migrations are therefore always applied before the first API call is processed.

3. **Create `MIGRATIONS.md` backward-compatibility checklist**
   Location: `src/PropelIQ.Api/Migrations/MIGRATIONS.md`

   Content covers:
   - **Naming convention**: `<YYYYMMDD>_<PascalCaseDescription>` — e.g., `20260506_AddAppointmentTable`
   - **Forbidden operations** in any migration (AC-3):
     - `DROP COLUMN` — use `[Obsolete]` column with `IsRequired(false)` for one deployment cycle first
     - `RENAME COLUMN` without alias — add new column + data copy migration + drop old column in the next release
     - `NOT NULL` constraint added to existing table without a default — use two-phase: first add nullable, second backfill + set NOT NULL
     - Removal of an index that is still referenced by active queries
   - **Allowed operations** in a single migration:
     - `ADD COLUMN` (nullable or with DEFAULT)
     - `CREATE TABLE`
     - `CREATE INDEX CONCURRENTLY` (non-blocking on PostgreSQL)
     - `DROP TABLE` (if no data references exist and prior version no longer writes to it)
   - **Review process**: Every migration PR must include a migration diff review against the checklist above before merge
   - **Rollback**: EF Core does not auto-rollback failed migrations in all cases — always test `dotnet ef database update <PreviousMigrationName>` in staging before production

4. **Add `## Database Migrations` section to README**
   ```markdown
   ## Database Migrations

   ### Creating a New Migration
   ```bash
   dotnet ef migrations add <YYYYMMDD_PascalCaseDescription> --project src/PropelIQ.Api
   ```

   ### Applying Migrations (Manual)
   ```bash
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migrations are also applied **automatically at application startup** by `MigrationService`.

   ### Rolling Back
   ```bash
   dotnet ef database update <PreviousMigrationName> --project src/PropelIQ.Api
   ```

   ### Backward-Compatibility Rules
   See `src/PropelIQ.Api/Migrations/MIGRATIONS.md` for the full checklist.
   All migrations must be backward-compatible for at least one prior deployed version (NFR-021, DR-014).
   ```

5. **Verify migration history is consistent post-task**
   After all prior tasks' migrations exist, the expected migration history in order is:
   ```
   InitialCreate                    (us_003/task_001 — pgvector extension)
   AddIdentityAndRefreshTokens      (us_004/task_001 — Identity + RefreshTokens tables)
   AddSecurityAuditLog              (us_004/task_002 — SecurityAuditLogs table)
   ```
   Run `dotnet ef migrations list --project src/PropelIQ.Api` to confirm all three are applied and no pending migrations exist.

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Program.cs                         ← MODIFY: add AddHostedService<MigrationService>
│       ├── Infrastructure/
│       │   └── Data/
│       │       ├── PropelIQDbContext.cs        ← from us_003/task_001 + us_004/task_001
│       │       └── MigrationService.cs        ← CREATE
│       └── Migrations/
│           ├── <InitialCreate>*.cs            ← from us_003/task_001
│           ├── <AddIdentityAndRefreshTokens>*.cs  ← from us_004/task_001
│           ├── <AddSecurityAuditLog>*.cs      ← from us_004/task_002
│           └── MIGRATIONS.md                  ← CREATE (governance doc)
└── README.md                                  ← MODIFY: add ## Database Migrations section
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Infrastructure/Data/MigrationService.cs` | IHostedService: applies pending migrations at startup; INFO log on success; ERROR + fail-fast on failure |
| CREATE | `Migrations/MIGRATIONS.md` | Backward-compatibility checklist: forbidden ops, allowed ops, naming convention, rollback guide |
| MODIFY | `Program.cs` | `builder.Services.AddHostedService<MigrationService>()` |
| MODIFY | `README.md` | `## Database Migrations` section with create/apply/rollback commands and MIGRATIONS.md reference |

## External References
- [EF Core — Migrations overview (.NET 8)](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/?tabs=dotnet-core-cli)
- [EF Core — Apply migrations at runtime (`Database.MigrateAsync`)](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying?tabs=dotnet-core-cli#apply-migrations-at-runtime)
- [EF Core — Transactions in migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing?tabs=dotnet-core-cli#transactions)
- [PostgreSQL — `CREATE INDEX CONCURRENTLY` (non-blocking)](https://www.postgresql.org/docs/16/sql-createindex.html#SQL-CREATEINDEX-CONCURRENTLY)
- [NFR-021 — Zero-downtime migration requirement](../../../docs/design.md)
- [DR-014 — Backward-compatible migration data requirement](../../../docs/design.md)

## Build Commands
```bash
# Verify migration history is consistent
dotnet ef migrations list --project src/PropelIQ.Api

# Apply any outstanding migrations (manual fallback)
dotnet ef database update --project src/PropelIQ.Api

# Build (MigrationService must compile cleanly)
dotnet build src/PropelIQ.Api

# Run — verify startup migration log:
# INFO: "EF Core migrations: schema is up to date. No pending migrations."
# or: "EF Core migrations: applying N pending migration(s): <names>"
# then: "EF Core migrations: all pending migrations applied successfully."
dotnet run --project src/PropelIQ.Api
```

## Implementation Validation Strategy
- [ ] `dotnet build` exits code 0 after adding `MigrationService`
- [ ] On `dotnet run` with an up-to-date schema: Serilog logs `"EF Core migrations: schema is up to date"` at INFO (AC-1)
- [ ] On `dotnet run` with a pending migration: Serilog logs the migration names then `"applied successfully"` at INFO (AC-1)
- [ ] On simulated migration failure (deliberate bad SQL in `Up()`): application startup halts; Serilog emits `LogError` with exception details; HTTP server does not start (edge case)
- [ ] `dotnet ef migrations list` shows all three prior migrations as applied with no pending entries
- [ ] `MIGRATIONS.md` exists in `Migrations/` folder and contains backward-compatibility rules (AC-3 governance)
- [ ] README `## Database Migrations` section has create, apply, and rollback commands

## Implementation Checklist
- [x] Create `Infrastructure/Data/MigrationService.cs` implementing `IHostedService` with `GetPendingMigrationsAsync` + `MigrateAsync` + fail-fast `throw` on error
- [x] Register `builder.Services.AddHostedService<MigrationService>()` in `Program.cs`
- [x] Create `Migrations/MIGRATIONS.md` with: naming convention, forbidden operations (DROP/RENAME), allowed operations, review process, rollback guide
- [x] Add `## Database Migrations` section to README with `dotnet ef` create, apply, rollback, and list commands
- [ ] Run `dotnet ef migrations list` to confirm migration history is consistent (InitialCreate → AddIdentityAndRefreshTokens → AddSecurityAuditLog)
- [ ] Run `dotnet run` and confirm Serilog INFO migration log appears before first HTTP request is served
- [ ] Verify application startup fails with `LogError` when a migration error is simulated (fail-fast validation)

## Evaluation Report

**Date:** 2026-05-07
**Build Result:** ✅ `dotnet build` — 0 Errors, 0 Warnings (verified)

**Files Created:**
- `src/PropelIQ.Api/Infrastructure/Data/MigrationService.cs` — `IHostedService` applying `GetPendingMigrationsAsync` + `MigrateAsync`; INFO on success; ERROR + re-throw on failure (fail-fast)
- `src/PropelIQ.Api/Migrations/MIGRATIONS.md` — backward-compatibility governance: naming convention, forbidden ops, allowed ops, review process, rollback guide

**Files Modified:**
- `src/PropelIQ.Api/Program.cs` — `builder.Services.AddHostedService<MigrationService>()` registered after Hangfire block, before `builder.Build()`
- `README.md` — `## Database Migrations` section added with create, apply, list, and rollback commands; reference to MIGRATIONS.md

**Acceptance Criteria Assessment:**
| Criterion | Status | Notes |
|-----------|--------|-------|
| AC-1: Migrations applied at startup; logged at INFO | ⚠️ Pending live test | `MigrationService` code path is correct. Requires PostgreSQL connection to confirm Serilog output. |
| AC-3: Backward-compatibility rules documented | ✅ Complete | `MIGRATIONS.md` codifies forbidden ops (DROP/RENAME), allowed ops, naming convention, and PR review checklist. |
| Edge case: Failed migration halts startup | ✅ Code complete | `catch { _logger.LogError(...); throw; }` re-throws to ASP.NET Core host, preventing HTTP server start. |

**Pending (requires live PostgreSQL environment):**
- `dotnet ef migrations list` confirms InitialCreate → AddIdentityAndRefreshTokens → AddSecurityAuditLog as applied
- `dotnet run` shows "EF Core migrations: schema is up to date" in Serilog output
- Simulated bad migration confirms startup halt with `LogError` and no HTTP traffic served
