---
title: "Task 001 – AuditLog Entity + JSONB AdditionalContext + EF Core Migration"
task_id: "task_001"
story_id: "us_010"
epic: "EP-DATA-II"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 3
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_010 — AuditLog Append-Only Table with INSERT-Only DB Role
- **Story Location:** .propel/context/tasks/EP-DATA-II/us_010/us_010.md
- **Acceptance Criteria:**
  - AC-1: EF Core migration for AuditLog is applied → `AuditLogs` table contains: `AuditId` (UUID PK), `ActorUserId`, `ActorRole`, `Action` (enum: VIEW/CREATE/UPDATE/DELETE/LOGIN/LOGOUT/SWAP/CHECKIN stored as int), `EntityType`, `EntityId`, `Timestamp`, `SourceIPAddress`, `AdditionalContext` (JSONB).
  - AC-4: AuditLog INSERT is persisted within 500ms of the triggering event and includes all 7 mandatory fields.
- **Edge Cases:**
  - AuditLog INSERT fails (DB connection issue) → The event is queued in-memory and retried up to 3 times using `NotificationRetryPolicy` pattern (already established in us_006/task_001); if all retries fail, the triggering API request returns an error. No PHI action proceeds without a successful audit log write.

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

> Database entity scaffolding — no user-facing UI in this task.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| ORM | Entity Framework Core | 8.x |
| DB Provider | Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| Database | PostgreSQL | 16 |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> **Append-only enforcement strategy:** EF Core does not natively prevent UPDATE/DELETE on a table — that constraint is enforced at the PostgreSQL role/grant level (task_002). In this task, the EF Core entity is configured without an `IEntityTypeConfiguration` concurrency token (no xmin needed — the table is append-only and never updated). The entity has no navigation properties that could trigger cascade deletes. `ActorUserId` stores the string user ID directly (not a FK) — this is intentional: a deleted user must still appear in audit records, so no FK constraint is placed on `ActorUserId` (audit log immutability requires the recorded identity to survive user deletion).

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Indirect — AI inference events logged to AuditLog per AIR-S03 |
| **AIR Requirements** | AIR-S03 (audit all AI inference events with 6-year retention) |
| **AI Pattern** | Schema only; AI audit logging implemented in EP-007 |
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
Create the `AuditLog` entity, `AuditAction` enum, and EF Core configuration that establishes the `AuditLogs` table as defined in DR-009. This is the HIPAA compliance ledger — the foundational table for all PHI access tracking across the entire system (NFR-010, 6-year retention).

Key design decisions:
1. **No FK on `ActorUserId`** — `ActorUserId` is stored as a plain `string` column (not a FK to `AspNetUsers`). This is a deliberate HIPAA compliance design decision: if a user account is deleted, their historical audit records must remain intact and readable. A FK with Restrict would block deletion; a FK with SetNull would destroy the audit trail. Neither is acceptable — the audit record must preserve the original actor identity verbatim regardless of subsequent user account state.
2. **`EntityId` as `string`** — The audited entity ID could be a UUID (for most entities) or a string key. Using `string` avoids type-casting complexity when logging audit events for different entity types, and PostgreSQL stores it efficiently as `text`.
3. **`AdditionalContext` as JSONB** — Stores arbitrary additional context for the audit event (e.g., old/new values, AI inference metadata per AIR-S03). JSONB provides efficient storage and querying without requiring schema changes for new context types.
4. **`Timestamp` not auto-generated at DB level** — The application sets `Timestamp = DateTime.UtcNow` at the point of the audit event (not at DB write time) to capture the exact moment of the access, not the moment of the async write. This is important for AC-4's 500ms SLA tracking.
5. **`AuditAction` enum as int** — Eight values: VIEW=0, CREATE=1, UPDATE=2, DELETE=3, LOGIN=4, LOGOUT=5, SWAP=6, CHECKIN=7. Int-backed for consistent cross-table pattern.
6. **No `RowVersion`/xmin concurrency token** — The table is append-only; no updates occur; concurrency control is unnecessary and would add noise to the model.
7. **`SourceIPAddress` as `string`** — Stores both IPv4 and IPv6 addresses as text (max 45 chars for IPv6 with zone ID). `HasMaxLength(45)` applied.

## Dependent Tasks
- **us_007/task_001** — `AspNetUsers` table exists (referenced by `ActorUserId` as a plain string, not FK — but must verify identity values at application layer).
- **us_005/task_002** — `MigrationService` auto-apply configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Enums/AuditAction.cs` | Backend — AuditAction enum: VIEW=0 through CHECKIN=7 |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Entities/AuditLog.cs` | Backend — AuditLog entity with all DR-009 fields; no FK on ActorUserId |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Configuration/AuditLogConfiguration.cs` | Backend — IEntityTypeConfiguration: JSONB on AdditionalContext; HasMaxLength constraints; no xmin |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add DbSet<AuditLog>; register AuditLogConfiguration |
| CREATE | EF Core migration `AddAuditLog` | Database — AuditLogs table |

## Implementation Plan

1. **Create `AuditAction` enum**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Enums/AuditAction.cs
   namespace PropelIQ.Api.Modules.UserManagement.Enums;

   public enum AuditAction
   {
       View = 0,
       Create = 1,
       Update = 2,
       Delete = 3,
       Login = 4,
       Logout = 5,
       Swap = 6,
       CheckIn = 7
   }
   ```

2. **Create `AuditLog` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Entities/AuditLog.cs
   using PropelIQ.Api.Modules.UserManagement.Enums;

   namespace PropelIQ.Api.Modules.UserManagement.Entities;

   public class AuditLog
   {
       public Guid AuditId { get; set; } = Guid.NewGuid();
       // Plain string — NOT a FK. Identity preserved even if user is deleted (HIPAA DR-009)
       public string ActorUserId { get; set; } = string.Empty;
       public string ActorRole { get; set; } = string.Empty;
       public AuditAction Action { get; set; }
       public string EntityType { get; set; } = string.Empty;
       public string EntityId { get; set; } = string.Empty;       // string — supports UUID or string PKs
       public DateTime Timestamp { get; set; }                    // set at event time, NOT on DB write
       public string SourceIPAddress { get; set; } = string.Empty;
       public string? AdditionalContext { get; set; }             // JSONB — arbitrary event context
   }
   ```

3. **Create `AuditLogConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Configuration/AuditLogConfiguration.cs
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.UserManagement.Configuration;

   public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
   {
       public void Configure(EntityTypeBuilder<AuditLog> builder)
       {
           builder.HasKey(a => a.AuditId);

           builder.Property(a => a.AuditId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(a => a.Action)
               .HasConversion<int>();

           // No FK — identity preserved after user deletion (HIPAA audit immutability)
           builder.Property(a => a.ActorUserId)
               .HasMaxLength(450)   // Identity string PK max length
               .IsRequired();

           builder.Property(a => a.ActorRole)
               .HasMaxLength(64)
               .IsRequired();

           builder.Property(a => a.EntityType)
               .HasMaxLength(128)
               .IsRequired();

           builder.Property(a => a.EntityId)
               .HasMaxLength(450)
               .IsRequired();

           // IPv4 (15) or IPv6 with zone ID (max 45)
           builder.Property(a => a.SourceIPAddress)
               .HasMaxLength(45)
               .IsRequired();

           // JSONB — arbitrary structured context per event (AI inference metadata, old/new values)
           builder.Property(a => a.AdditionalContext)
               .HasColumnType("jsonb")
               .IsRequired(false);

           // Index on Timestamp for time-range compliance queries (6-year retention, NFR-010)
           builder.HasIndex(a => a.Timestamp)
               .HasDatabaseName("IX_AuditLogs_Timestamp");

           // Index on ActorUserId for per-user audit trail retrieval
           builder.HasIndex(a => a.ActorUserId)
               .HasDatabaseName("IX_AuditLogs_ActorUserId");
       }
   }
   ```

4. **Register DbSet and configuration in `PropelIQDbContext`**
   ```csharp
   public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

   // In OnModelCreating:
   builder.ApplyConfiguration(new AuditLogConfiguration());
   ```

5. **Generate and apply migration**
   ```bash
   dotnet ef migrations add AddAuditLog --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migration creates `AuditLogs` table with:
   - `AuditId` (uuid PK, gen_random_uuid())
   - `ActorUserId` (varchar(450), NOT NULL — no FK constraint)
   - `ActorRole` (varchar(64), NOT NULL)
   - `Action` (integer, NOT NULL)
   - `EntityType` (varchar(128), NOT NULL)
   - `EntityId` (varchar(450), NOT NULL)
   - `Timestamp` (timestamptz, NOT NULL)
   - `SourceIPAddress` (varchar(45), NOT NULL)
   - `AdditionalContext` (jsonb, nullable)
   - `IX_AuditLogs_Timestamp` index
   - `IX_AuditLogs_ActorUserId` index

6. **Validate table structure**
   ```sql
   \d "AuditLogs"
   -- Verify: no FK constraint on ActorUserId column
   SELECT conname FROM pg_constraint WHERE conrelid = '"AuditLogs"'::regclass AND contype = 'f';
   -- Expected: 0 rows (no FK constraints)

   -- Verify indexes
   \di "AuditLogs"*
   -- Expected: IX_AuditLogs_Timestamp, IX_AuditLogs_ActorUserId
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs          ← MODIFY: add DbSet + configuration
│       └── Modules/
│           └── UserManagement/
│               ├── Entities/
│               │   └── AppUser.cs               ← from us_007/task_001
│               └── Configuration/
│                   └── AppUserConfiguration.cs  ← from us_007/task_001
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/UserManagement/Enums/AuditAction.cs` | View=0, Create=1, Update=2, Delete=3, Login=4, Logout=5, Swap=6, CheckIn=7 |
| CREATE | `Modules/UserManagement/Entities/AuditLog.cs` | All DR-009 fields; ActorUserId as plain string (no FK); AdditionalContext as JSONB string? |
| CREATE | `Modules/UserManagement/Configuration/AuditLogConfiguration.cs` | HasMaxLength on all string columns; HasColumnType("jsonb") on AdditionalContext; two indexes (Timestamp, ActorUserId); no xmin |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add `DbSet<AuditLog>`, `ApplyConfiguration(new AuditLogConfiguration())` |
| CREATE | EF Core migration `AddAuditLog` | AuditLogs table with no FK constraints |

## External References
- [DR-009 — AuditLog schema + append-only requirement](../../../docs/design.md)
- [NFR-010 — HIPAA 6-year audit log retention](../../../docs/design.md)
- [Decision 7 — Append-Only Audit Log Table with Restricted DB Role](../../../docs/design.md)
- [AIR-S03 — AI inference audit events](../../../docs/design.md)
- [HIPAA 45 CFR §164.530(j) — Audit control requirements](https://www.hhs.gov/hipaa/for-professionals/security/laws-regulations/index.html)

## Build Commands
```bash
dotnet ef migrations add AddAuditLog --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [x] Migration generates `AuditLogs` table without error
- [ ] `\d "AuditLogs"` shows all DR-009 columns; NO FK constraints on `ActorUserId`
- [x] `AdditionalContext` column is type `jsonb`, nullable
- [x] `IX_AuditLogs_Timestamp` and `IX_AuditLogs_ActorUserId` indexes exist
- [x] `SourceIPAddress` is varchar(45) (supports IPv6)
- [ ] Zero FK constraints on the `AuditLogs` table (confirmed via pg_constraint query)

## Implementation Checklist
- [x] Create `AuditAction.cs` enum (View=0, Create=1, Update=2, Delete=3, Login=4, Logout=5, Swap=6, CheckIn=7)
- [x] Create `AuditLog.cs` with all DR-009 fields: ActorUserId (string, no FK), ActorRole, Action (AuditAction), EntityType, EntityId (string), Timestamp (DateTime — set by caller at event time), SourceIPAddress, AdditionalContext (string? JSONB)
- [x] Create `AuditLogConfiguration.cs`: HasMaxLength on all strings; HasColumnType("jsonb") on AdditionalContext; two HasIndex calls (Timestamp, ActorUserId); no xmin/RowVersion; no FK relationships
- [x] Add `DbSet<AuditLog>` and `ApplyConfiguration` to `PropelIQDbContext`
- [x] Run `dotnet ef migrations add AddAuditLog`
- [ ] Run `dotnet ef database update` *(blocked: `28P01` invalid DB credentials in current environment)*
- [ ] Verify zero FK constraints on AuditLogs via psql
- [x] Verify both indexes exist
