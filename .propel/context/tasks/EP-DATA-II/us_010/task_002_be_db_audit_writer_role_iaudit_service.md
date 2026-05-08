---
title: "Task 002 – audit_writer PostgreSQL Role + INSERT-Only Grants + IAuditService + Migration SQL"
task_id: "task_002"
story_id: "us_010"
epic: "EP-DATA-II"
layer: "Backend / Database + Infrastructure"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_010 — AuditLog Append-Only Table with INSERT-Only DB Role
- **Story Location:** .propel/context/tasks/EP-DATA-II/us_010/us_010.md
- **Acceptance Criteria:**
  - AC-2: `audit_writer` PostgreSQL role attempts UPDATE or DELETE on `AuditLogs` → PostgreSQL rejects with `ERROR: permission denied for table AuditLogs`.
  - AC-3: Application runtime database user attempts UPDATE or DELETE on `AuditLogs` via EF Core → fails with a database permission error.
  - AC-4: AuditLog service writes entry within 500ms; includes `ActorUserId`, `ActorRole`, `Action`, `EntityType`, `EntityId`, `Timestamp`, `SourceIPAddress`.
- **Edge Cases:**
  - AuditLog INSERT fails (DB connection issue) → In-memory retry queue: up to 3 attempts. On exhaustion, the API request fails (no PHI action proceeds without successful audit write). The `IAuditService` implementation uses the `NotificationRetryPolicy` pattern (3 attempts, 1s/2s backoff, WARN on exhaust).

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

> Infrastructure + backend service — no user-facing UI in this task.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| ORM | Entity Framework Core | 8.x |
| DB Provider | Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| Database | PostgreSQL | 16 |
| Logging | Serilog 3.x | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> **PostgreSQL role strategy:** The `audit_writer` role is a dedicated PostgreSQL role with GRANT INSERT ON `AuditLogs` only — no UPDATE, DELETE, SELECT. The EF Core migration adds the role creation and grant SQL via `migrationBuilder.Sql(...)`. The application runtime connection string must reference the `audit_writer` role when writing audit logs; this can be a second `IDbContextFactory` or a dedicated `AuditDbContext` connection string in `appsettings.json`. For Phase 1, a single `PropelIQDbContext` is used and the `audit_writer` role is created but the connection string isolation is documented as an operational hardening step for the security team.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Indirect — IAuditService is called by AI inference pipeline (AIR-S03) |
| **AIR Requirements** | AIR-S03 |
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
Establish the PostgreSQL `audit_writer` role with INSERT-only grants on the `AuditLogs` table and implement the `IAuditService` / `AuditService` pair that all controllers and services use to write audit entries. The role creation SQL is embedded in a dedicated EF Core migration. The `IAuditService` enforces the 500ms write SLA (AC-4) and the 3-retry error policy (edge case).

Key design decisions:
1. **Role creation in migration** — PostgreSQL role/grant DDL is not managed by EF Core schema operations. The `AddAuditWriterRole` migration uses `migrationBuilder.Sql(suppressTransaction: true)` for `CREATE ROLE` (which cannot run inside a transaction in some PostgreSQL versions). The SQL is idempotent: `DO $$ BEGIN IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'audit_writer') THEN CREATE ROLE audit_writer; END IF; END $$;`.
2. **REVOKE ALL before targeted GRANT** — The migration explicitly `REVOKE ALL ON "AuditLogs" FROM PUBLIC` and then `GRANT INSERT ON "AuditLogs" TO audit_writer`. This prevents the default `PUBLIC` privileges from allowing any application user to UPDATE/DELETE the table (AC-2, AC-3).
3. **`IAuditService` / `AuditService`** — Registered as `IHostedService`-adjacent but called synchronously from controller actions. Uses `PropelIQDbContext` directly with `context.AuditLogs.Add(entry); await context.SaveChangesAsync()`. The 500ms SLA is met by using a dedicated `IDbContextFactory<PropelIQDbContext>` to avoid context contention on busy endpoints.
4. **`AuditServiceExtensions.AddAuditService()`** — Registers `IAuditService` as Scoped (one per HTTP request) in `Program.cs`. Controller/service injects `IAuditService` and calls `await auditService.LogAsync(...)`.
5. **Retry policy reuse** — The same `NotificationRetryPolicy` pattern (3 attempts, 1s/2s backoff, WARN log on exhaust) established in us_006/task_001 is applied to the `IAuditService` INSERT. On failure after 3 retries, a `AuditLogException` is thrown, bubbling up to the global exception handler and returning a 500 to the caller — no silent failure.
6. **`AuditLogRequest` record** — A lightweight immutable record passed to `IAuditService.LogAsync()` so callers construct the audit entry cleanly without referencing the entity directly. Contains all 7 mandatory AC-4 fields.
7. **`ActorUserId` and `SourceIPAddress` extraction** — `IAuditService` accepts these as explicit parameters (not auto-extracted from `HttpContext`) so non-HTTP callers (Hangfire jobs, background services) can also write audit entries with correct actor context.

## Dependent Tasks
- **us_010/task_001** — `AuditLogs` table must exist (this task grants permissions and creates the service layer).
- **us_006/task_001** — `NotificationRetryPolicy` pattern established (retry semantics reused).
- **us_002/task_001** — Global exception handler in `Program.cs` (catches `AuditLogException`).

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/IAuditService.cs` | Backend — IAuditService interface with LogAsync method |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/AuditService.cs` | Backend — AuditService implementation; IDbContextFactory; 3-retry policy |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/AuditLogRequest.cs` | Backend — AuditLogRequest record (immutable DTO for callers) |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Exceptions/AuditLogException.cs` | Backend — AuditLogException (thrown when all retries exhausted) |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Extensions/AuditServiceExtensions.cs` | Backend — AddAuditService() extension for Program.cs DI registration |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Call `builder.Services.AddAuditService()` |
| CREATE | EF Core migration `AddAuditWriterRole` | Database — PostgreSQL audit_writer role + REVOKE ALL + GRANT INSERT |

## Implementation Plan

1. **Create `AuditLogRequest` record**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Models/AuditLogRequest.cs
   using PropelIQ.Api.Modules.UserManagement.Enums;

   namespace PropelIQ.Api.Modules.UserManagement.Models;

   public sealed record AuditLogRequest(
       string ActorUserId,
       string ActorRole,
       AuditAction Action,
       string EntityType,
       string EntityId,
       string SourceIPAddress,
       string? AdditionalContext = null   // JSONB — optional structured context
   );
   ```

2. **Create `AuditLogException`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Exceptions/AuditLogException.cs
   namespace PropelIQ.Api.Modules.UserManagement.Exceptions;

   public sealed class AuditLogException : Exception
   {
       public AuditLogException(string message, Exception innerException)
           : base(message, innerException) { }
   }
   ```

3. **Create `IAuditService`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Services/IAuditService.cs
   using PropelIQ.Api.Modules.UserManagement.Models;

   namespace PropelIQ.Api.Modules.UserManagement.Services;

   public interface IAuditService
   {
       Task LogAsync(AuditLogRequest request, CancellationToken cancellationToken = default);
   }
   ```

4. **Create `AuditService`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Services/AuditService.cs
   using Microsoft.EntityFrameworkCore;
   using PropelIQ.Api.Infrastructure.Data;
   using PropelIQ.Api.Modules.UserManagement.Entities;
   using PropelIQ.Api.Modules.UserManagement.Exceptions;
   using PropelIQ.Api.Modules.UserManagement.Models;

   namespace PropelIQ.Api.Modules.UserManagement.Services;

   public sealed class AuditService : IAuditService
   {
       private const int MaxRetries = 3;
       private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)];

       private readonly IDbContextFactory<PropelIQDbContext> _contextFactory;
       private readonly ILogger<AuditService> _logger;

       public AuditService(
           IDbContextFactory<PropelIQDbContext> contextFactory,
           ILogger<AuditService> logger)
       {
           _contextFactory = contextFactory;
           _logger = logger;
       }

       public async Task LogAsync(AuditLogRequest request, CancellationToken cancellationToken = default)
       {
           var entry = new AuditLog
           {
               ActorUserId = request.ActorUserId,
               ActorRole = request.ActorRole,
               Action = request.Action,
               EntityType = request.EntityType,
               EntityId = request.EntityId,
               Timestamp = DateTime.UtcNow,   // captured at write time (closest to event time)
               SourceIPAddress = request.SourceIPAddress,
               AdditionalContext = request.AdditionalContext
           };

           Exception? lastException = null;
           for (int attempt = 1; attempt <= MaxRetries; attempt++)
           {
               try
               {
                   await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
                   context.AuditLogs.Add(entry);
                   await context.SaveChangesAsync(cancellationToken);
                   _logger.LogDebug("Audit log written. Actor={ActorUserId} Action={Action} Entity={EntityType}/{EntityId}",
                       entry.ActorUserId, entry.Action, entry.EntityType, entry.EntityId);
                   return;
               }
               catch (Exception ex) when (attempt < MaxRetries)
               {
                   lastException = ex;
                   _logger.LogDebug(ex, "Audit log attempt {Attempt} failed. Retrying.", attempt);
                   await Task.Delay(RetryDelays[attempt - 1], cancellationToken);
               }
               catch (Exception ex)
               {
                   lastException = ex;
               }
           }

           _logger.LogWarning(lastException,
               "Audit log INSERT failed after {MaxRetries} attempts. Actor={ActorUserId} Action={Action}",
               MaxRetries, entry.ActorUserId, entry.Action);

           throw new AuditLogException(
               $"Audit log INSERT failed after {MaxRetries} attempts for action {entry.Action} on {entry.EntityType}/{entry.EntityId}.",
               lastException!);
       }
   }
   ```

5. **Create `AuditServiceExtensions`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Extensions/AuditServiceExtensions.cs
   using PropelIQ.Api.Modules.UserManagement.Services;

   namespace PropelIQ.Api.Modules.UserManagement.Extensions;

   public static class AuditServiceExtensions
   {
       public static IServiceCollection AddAuditService(this IServiceCollection services)
       {
           services.AddScoped<IAuditService, AuditService>();
           return services;
       }
   }
   ```

6. **Register in `Program.cs`**
   ```csharp
   builder.Services.AddAuditService();
   // Also ensure IDbContextFactory is registered (AddDbContextFactory):
   builder.Services.AddDbContextFactory<PropelIQDbContext>(/* same options as AddDbContext */);
   ```

7. **Generate `AddAuditWriterRole` migration with role/grant SQL**
   ```bash
   dotnet ef migrations add AddAuditWriterRole --project src/PropelIQ.Api
   ```
   Then **manually add** the following SQL to the generated migration's `Up()` and `Down()`:
   ```csharp
   // Up()
   // Create audit_writer role idempotently (cannot run in transaction on older PG versions)
   migrationBuilder.Sql(@"
       DO $$ BEGIN
           IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'audit_writer') THEN
               CREATE ROLE audit_writer;
           END IF;
       END $$;",
       suppressTransaction: true);

   // Revoke PUBLIC defaults, then grant INSERT-only to audit_writer
   migrationBuilder.Sql(@"
       REVOKE ALL ON ""AuditLogs"" FROM PUBLIC;
       GRANT INSERT ON ""AuditLogs"" TO audit_writer;",
       suppressTransaction: false);

   // Down()
   migrationBuilder.Sql(@"
       REVOKE INSERT ON ""AuditLogs"" FROM audit_writer;
       GRANT ALL ON ""AuditLogs"" TO PUBLIC;",
       suppressTransaction: false);
   ```

8. **Apply migration and validate permissions (AC-2, AC-3)**
   ```bash
   dotnet ef database update --project src/PropelIQ.Api
   ```
   ```sql
   -- Validate audit_writer has INSERT only
   \dp "AuditLogs"
   -- Expected: audit_writer=a (a = INSERT in psql privilege notation, no r/w/d/D/x/t)

   -- Confirm UPDATE fails for audit_writer
   SET ROLE audit_writer;
   UPDATE "AuditLogs" SET "ActorRole" = 'test' WHERE 1=0;
   -- Expected: ERROR: permission denied for table AuditLogs

   -- Confirm DELETE fails for audit_writer
   DELETE FROM "AuditLogs" WHERE 1=0;
   -- Expected: ERROR: permission denied for table AuditLogs

   RESET ROLE;
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Program.cs                           ← MODIFY: AddAuditService()
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs
│       └── Modules/
│           └── UserManagement/
│               ├── Entities/
│               │   ├── AppUser.cs
│               │   └── AuditLog.cs             ← from task_001
│               ├── Enums/
│               │   └── AuditAction.cs          ← from task_001
│               └── Configuration/
│                   └── AuditLogConfiguration.cs ← from task_001
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/UserManagement/Models/AuditLogRequest.cs` | Immutable record with 7 mandatory AC-4 fields + optional AdditionalContext |
| CREATE | `Modules/UserManagement/Exceptions/AuditLogException.cs` | Thrown when all 3 INSERT retries exhausted |
| CREATE | `Modules/UserManagement/Services/IAuditService.cs` | Interface: `Task LogAsync(AuditLogRequest, CancellationToken)` |
| CREATE | `Modules/UserManagement/Services/AuditService.cs` | IDbContextFactory-based; 3-retry (1s/2s backoff); WARN + throw AuditLogException on exhaustion |
| CREATE | `Modules/UserManagement/Extensions/AuditServiceExtensions.cs` | `AddAuditService()` — registers IAuditService as Scoped |
| MODIFY | `Program.cs` | `builder.Services.AddAuditService()`; ensure `AddDbContextFactory<PropelIQDbContext>` registered |
| CREATE | EF Core migration `AddAuditWriterRole` | CREATE ROLE audit_writer (idempotent, suppressTransaction); REVOKE ALL FROM PUBLIC; GRANT INSERT TO audit_writer |

## External References
- [PostgreSQL — GRANT/REVOKE syntax](https://www.postgresql.org/docs/16/sql-grant.html)
- [PostgreSQL — CREATE ROLE](https://www.postgresql.org/docs/16/sql-createrole.html)
- [EF Core — IDbContextFactory](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/#using-a-dbcontext-factory-eg-for-blazor)
- [DR-009 — AuditLog INSERT-only requirement](../../../docs/design.md)
- [Decision 7 — Append-Only Audit Log Table with Restricted DB Role](../../../docs/design.md)
- [NFR-010 — HIPAA 6-year audit retention](../../../docs/design.md)

## Build Commands
```bash
dotnet ef migrations add AddAuditWriterRole --project src/PropelIQ.Api
# Manually add role/grant SQL to migration Up() and Down()
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [ ] `AddAuditWriterRole` migration applied without error *(blocked: `28P01` invalid DB credentials in current environment)*
- [ ] `\dp "AuditLogs"` shows `audit_writer=a` (INSERT only)
- [ ] `SET ROLE audit_writer; UPDATE "AuditLogs" SET "ActorRole"='x' WHERE 1=0;` → `ERROR: permission denied` (AC-2)
- [ ] `SET ROLE audit_writer; DELETE FROM "AuditLogs" WHERE 1=0;` → `ERROR: permission denied` (AC-2, AC-3)
- [ ] `IAuditService.LogAsync()` successfully inserts an `AuditLog` row via `IDbContextFactory` *(implementation completed and compiles; runtime DB insert blocked by `28P01` credentials)*
- [ ] Retry logic: simulate DB failure → verify WARN log emitted after 3 attempts *(implemented in `AuditService`; runtime execution pending DB credentials)*
- [ ] `AuditLogException` thrown on retry exhaustion → global exception handler returns 500 *(exception throw path implemented; runtime handler verification pending DB credentials)*

## Implementation Checklist
- [x] Create `AuditLogRequest.cs` sealed record with all 7 AC-4 fields + optional `AdditionalContext`
- [x] Create `AuditLogException.cs` (sealed Exception subclass)
- [x] Create `IAuditService.cs` interface (`Task LogAsync(AuditLogRequest, CancellationToken)`)
- [x] Create `AuditService.cs`: `IDbContextFactory<PropelIQDbContext>`, 3-retry loop (1s/2s delays), DEBUG log on success, WARN + throw `AuditLogException` on exhaustion
- [x] Create `AuditServiceExtensions.cs` with `AddAuditService()` — Scoped registration
- [x] Modify `Program.cs`: add `builder.Services.AddAuditService()` and ensure `AddDbContextFactory<PropelIQDbContext>` is registered
- [x] Run `dotnet ef migrations add AddAuditWriterRole`
- [x] Manually add `CREATE ROLE audit_writer` (suppressTransaction:true), `REVOKE ALL FROM PUBLIC`, `GRANT INSERT TO audit_writer` SQL to migration `Up()`
- [ ] Run `dotnet ef database update` *(blocked: `28P01` invalid DB credentials in current environment)*
- [ ] Validate `audit_writer` has INSERT-only via `\dp "AuditLogs"` and permission denied tests
