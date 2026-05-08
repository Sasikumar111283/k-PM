---
title: "Task 002 – AppointmentSlot + Appointment Entities + Optimistic Concurrency + Migrations"
task_id: "task_002"
story_id: "us_007"
epic: "EP-DATA-I"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_007 — User + AppointmentSlot + Appointment Entity Scaffolding
- **Story Location:** .propel/context/tasks/EP-DATA-I/us_007/us_007.md
- **Acceptance Criteria:**
  - AC-2: EF Core migration for AppointmentSlot applied → `AppointmentSlots` table contains: `SlotId` (UUID PK), `StartDateTime`, `EndDateTime`, `Status` (Available/Booked/Reserved enum), `RowVersion` (concurrency token), composite index on `(StartDateTime, Status)`.
  - AC-3: EF Core migration for Appointment applied → `Appointments` table contains: `AppointmentId` (UUID PK), `PatientId` (FK → Users), `SlotId` (FK → AppointmentSlots), `PreferredSlotId` (nullable FK → AppointmentSlots), `AppointmentType`, `Status` (state machine enum), `NoShowRiskScore`, `NoShowRiskLevel`, `InsurancePreCheckResult`, `CreatedAt`, `RowVersion`.
  - AC-4: Concurrent UPDATE on same AppointmentSlot row → EF Core raises `DbUpdateConcurrencyException` on the second commit — no silent data overwrite.
- **Edge Cases:**
  - Appointment `Status` invalid state transition (e.g., Completed → Confirmed) → state machine validation at application service layer; DB stores enum value; invalid transitions rejected before DB write.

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

> Database entity scaffolding — no user-facing UI involved.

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

> `RowVersion` optimistic concurrency on PostgreSQL uses `xmin` (the system column tracking the row's transaction ID) via Npgsql's `UseXminAsConcurrencyToken()`. This is PostgreSQL-native and requires no explicit `ROWVERSION` column — EF Core compares the `xmin` value at UPDATE time and raises `DbUpdateConcurrencyException` if it has changed since the entity was read (NFR-015, NFR-019, AC-4).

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
Create the `AppointmentSlot` and `Appointment` domain entities with full EF Core configuration (DR-002, DR-003) and generate the migration that establishes these tables in PostgreSQL. This is the core booking schema that all appointment, waitlist, and swap features depend on.

Key design decisions:
1. **`xmin` as concurrency token** — PostgreSQL's built-in `xmin` system column is used as the `RowVersion` concurrency token via `UseXminAsConcurrencyToken()` in Npgsql. No additional column is needed. EF Core reads `xmin` on SELECT and includes it in the `WHERE` clause on UPDATE — if another transaction modified the row between the SELECT and the UPDATE, `xmin` will differ and EF Core raises `DbUpdateConcurrencyException` (AC-4, NFR-015).
2. **Enum columns stored as `int`** — `SlotStatus` and `AppointmentStatus` are int-backed enums. This avoids PostgreSQL custom enum types (which require additional migration complexity when adding new values) and is directly queryable.
3. **`PreferredSlotId` nullable FK** — Allows a null value when no preferred slot swap is registered; the slot swap feature (EP-002) sets this field when a patient opts into the waitlist.
4. **Composite index on `(StartDateTime, Status)`** — Critical for availability queries that filter by date range and status (Available only). Placed on `AppointmentSlots` as specified by DR-003.
5. **`NoShowRiskScore` as `decimal(5,4)`** — Stores the AI-predicted 0.0–1.0 probability score from the no-show risk model (EP-006) with 4 decimal places of precision.

## Dependent Tasks
- **us_007/task_001** — Same-story — `PropelIQDbContext.OnModelCreating` must exist and `AppUserConfiguration` must be registered before adding more configurations.
- **us_005/task_002** — Foundational — `MigrationService` auto-apply must be configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Entities/AppointmentSlot.cs` | Backend — AppointmentSlot entity |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Entities/Appointment.cs` | Backend — Appointment entity |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Enums/SlotStatus.cs` | Backend — SlotStatus enum: Available=0, Booked=1, Reserved=2 |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Enums/AppointmentStatus.cs` | Backend — AppointmentStatus enum: Draft=0, Confirmed=1, Arrived=2, Completed=3, Cancelled=4 |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Enums/NoShowRiskLevel.cs` | Backend — NoShowRiskLevel enum: Low=0, Medium=1, High=2 |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Enums/AppointmentType.cs` | Backend — AppointmentType enum: InPerson=0, Telehealth=1 |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Configuration/AppointmentSlotConfiguration.cs` | Backend — IEntityTypeConfiguration: xmin concurrency token, composite index |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/Configuration/AppointmentConfiguration.cs` | Backend — IEntityTypeConfiguration: FKs, nullable PreferredSlotId, decimal precision |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add DbSet<AppointmentSlot>, DbSet<Appointment>; register configurations |
| CREATE | EF Core migration (auto-named) | Database — AppointmentSlots + Appointments tables with indexes |

## Implementation Plan

1. **Create enums**
   ```csharp
   // src/PropelIQ.Api/Modules/Scheduling/Enums/SlotStatus.cs
   namespace PropelIQ.Api.Modules.Scheduling.Enums;
   public enum SlotStatus { Available = 0, Booked = 1, Reserved = 2 }

   // src/PropelIQ.Api/Modules/Scheduling/Enums/AppointmentStatus.cs
   namespace PropelIQ.Api.Modules.Scheduling.Enums;
   public enum AppointmentStatus { Draft = 0, Confirmed = 1, Arrived = 2, Completed = 3, Cancelled = 4 }

   // src/PropelIQ.Api/Modules/Scheduling/Enums/NoShowRiskLevel.cs
   namespace PropelIQ.Api.Modules.Scheduling.Enums;
   public enum NoShowRiskLevel { Low = 0, Medium = 1, High = 2 }

   // src/PropelIQ.Api/Modules/Scheduling/Enums/AppointmentType.cs
   namespace PropelIQ.Api.Modules.Scheduling.Enums;
   public enum AppointmentType { InPerson = 0, Telehealth = 1 }
   ```

2. **Create `AppointmentSlot` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/Scheduling/Entities/AppointmentSlot.cs
   using PropelIQ.Api.Modules.Scheduling.Enums;

   namespace PropelIQ.Api.Modules.Scheduling.Entities;

   public class AppointmentSlot
   {
       public Guid SlotId { get; set; } = Guid.NewGuid();
       public DateTime StartDateTime { get; set; }
       public DateTime EndDateTime { get; set; }
       public SlotStatus Status { get; set; } = SlotStatus.Available;

       // xmin-based concurrency token — mapped via UseXminAsConcurrencyToken()
       // This property is NOT a column; it holds the xmin system column value
       public uint RowVersion { get; set; }

       // Navigation
       public ICollection<Appointment> Appointments { get; set; } = [];
       public ICollection<Appointment> PreferredByAppointments { get; set; } = [];
   }
   ```

3. **Create `Appointment` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/Scheduling/Entities/Appointment.cs
   using PropelIQ.Api.Modules.Scheduling.Enums;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.Scheduling.Entities;

   public class Appointment
   {
       public Guid AppointmentId { get; set; } = Guid.NewGuid();
       public string PatientId { get; set; } = string.Empty;      // FK → AspNetUsers.Id (string)
       public Guid SlotId { get; set; }
       public Guid? PreferredSlotId { get; set; }                  // nullable — set when swap registered
       public AppointmentType AppointmentType { get; set; }
       public AppointmentStatus Status { get; set; } = AppointmentStatus.Draft;
       public decimal? NoShowRiskScore { get; set; }               // 0.0000–1.0000 (AI-predicted)
       public NoShowRiskLevel? NoShowRiskLevel { get; set; }       // Low/Medium/High
       public string? InsurancePreCheckResult { get; set; }        // JSON blob from insurance check
       public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

       // xmin-based concurrency token
       public uint RowVersion { get; set; }

       // Navigation
       public AppUser Patient { get; set; } = null!;
       public AppointmentSlot Slot { get; set; } = null!;
       public AppointmentSlot? PreferredSlot { get; set; }
   }
   ```

4. **Create `AppointmentSlotConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/Scheduling/Configuration/AppointmentSlotConfiguration.cs
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace PropelIQ.Api.Modules.Scheduling.Configuration;

   public class AppointmentSlotConfiguration : IEntityTypeConfiguration<AppointmentSlot>
   {
       public void Configure(EntityTypeBuilder<AppointmentSlot> builder)
       {
           builder.HasKey(s => s.SlotId);

           // UUID generated by PostgreSQL gen_random_uuid() via ValueGeneratedOnAdd
           builder.Property(s => s.SlotId)
               .HasDefaultValueSql("gen_random_uuid()");

           // xmin as optimistic concurrency token (AC-4, NFR-015)
           builder.UseXminAsConcurrencyToken();

           builder.Property(s => s.Status)
               .HasConversion<int>()
               .HasDefaultValue(SlotStatus.Available);

           // Composite index on (StartDateTime, Status) for availability queries (DR-003)
           builder.HasIndex(s => new { s.StartDateTime, s.Status })
               .HasDatabaseName("IX_AppointmentSlots_StartDateTime_Status");
       }
   }
   ```

5. **Create `AppointmentConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/Scheduling/Configuration/AppointmentConfiguration.cs
   public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
   {
       public void Configure(EntityTypeBuilder<Appointment> builder)
       {
           builder.HasKey(a => a.AppointmentId);

           builder.Property(a => a.AppointmentId)
               .HasDefaultValueSql("gen_random_uuid()");

           // xmin optimistic concurrency on Appointment as well (DR-002)
           builder.UseXminAsConcurrencyToken();

           // FK: PatientId → AspNetUsers.Id
           builder.HasOne(a => a.Patient)
               .WithMany()
               .HasForeignKey(a => a.PatientId)
               .OnDelete(DeleteBehavior.Restrict);   // Don't cascade delete appointments on user delete

           // FK: SlotId → AppointmentSlots
           builder.HasOne(a => a.Slot)
               .WithMany(s => s.Appointments)
               .HasForeignKey(a => a.SlotId)
               .OnDelete(DeleteBehavior.Restrict);

           // FK: PreferredSlotId → AppointmentSlots (nullable)
           builder.HasOne(a => a.PreferredSlot)
               .WithMany(s => s.PreferredByAppointments)
               .HasForeignKey(a => a.PreferredSlotId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.SetNull);

           // NoShowRiskScore: 0.0000–1.0000 (4 decimal places)
           builder.Property(a => a.NoShowRiskScore)
               .HasColumnType("decimal(5,4)")
               .IsRequired(false);

           builder.Property(a => a.NoShowRiskLevel)
               .HasConversion<int>()
               .IsRequired(false);

           builder.Property(a => a.AppointmentType)
               .HasConversion<int>();

           builder.Property(a => a.Status)
               .HasConversion<int>()
               .HasDefaultValue(AppointmentStatus.Draft);

           // InsurancePreCheckResult as JSONB for structured insurance data
           builder.Property(a => a.InsurancePreCheckResult)
               .HasColumnType("text")
               .IsRequired(false);
       }
   }
   ```

6. **Register DbSets and configurations in `PropelIQDbContext`**
   ```csharp
   // Add to PropelIQDbContext:
   public DbSet<AppointmentSlot> AppointmentSlots => Set<AppointmentSlot>();
   public DbSet<Appointment> Appointments => Set<Appointment>();

   // In OnModelCreating, add after AppUserConfiguration:
   builder.ApplyConfiguration(new AppointmentSlotConfiguration());
   builder.ApplyConfiguration(new AppointmentConfiguration());
   ```

7. **Generate and apply migration**
   ```bash
   dotnet ef migrations add AddAppointmentSlotAndAppointment --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migration creates:
   - `AppointmentSlots` table with `SlotId` (UUID PK, gen_random_uuid()), `StartDateTime`, `EndDateTime`, `Status` (int), and `IX_AppointmentSlots_StartDateTime_Status` composite index
   - `Appointments` table with all DR-002 columns, FK constraints, and `decimal(5,4)` for `NoShowRiskScore`
   - `xmin` is a PostgreSQL system column — no explicit `RowVersion` column appears in the migration; EF Core reads it automatically via `UseXminAsConcurrencyToken()`

8. **Validate optimistic concurrency (AC-4)**
   After migration, validate via a manual SQL simulation:
   ```sql
   -- Insert a test slot
   INSERT INTO "AppointmentSlots" ("SlotId", "StartDateTime", "EndDateTime", "Status")
   VALUES (gen_random_uuid(), NOW() + INTERVAL '1 day', NOW() + INTERVAL '1 day 30 minutes', 0);

   -- In two separate psql sessions, run concurrent UPDATE and observe xmin change
   -- Session 1: SELECT "SlotId", xmin FROM "AppointmentSlots" LIMIT 1;
   -- Session 2: Same SELECT
   -- Session 1: UPDATE with xmin check → succeeds
   -- Session 2: UPDATE with old xmin → EF Core raises DbUpdateConcurrencyException
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs       ← MODIFY: add DbSets + configurations
│       └── Modules/
│           ├── Scheduling/                    ← CREATE
│           │   ├── Entities/
│           │   ├── Enums/
│           │   └── Configuration/
│           └── UserManagement/
│               ├── Entities/
│               │   └── AppUser.cs             ← from task_001
│               └── Configuration/
│                   └── AppUserConfiguration.cs ← from task_001
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/Scheduling/Enums/SlotStatus.cs` | Available=0, Booked=1, Reserved=2 |
| CREATE | `Modules/Scheduling/Enums/AppointmentStatus.cs` | Draft=0, Confirmed=1, Arrived=2, Completed=3, Cancelled=4 |
| CREATE | `Modules/Scheduling/Enums/NoShowRiskLevel.cs` | Low=0, Medium=1, High=2 |
| CREATE | `Modules/Scheduling/Enums/AppointmentType.cs` | InPerson=0, Telehealth=1 |
| CREATE | `Modules/Scheduling/Entities/AppointmentSlot.cs` | SlotId (UUID), StartDateTime, EndDateTime, Status, RowVersion (xmin), navigation collections |
| CREATE | `Modules/Scheduling/Entities/Appointment.cs` | AppointmentId (UUID), PatientId (FK), SlotId (FK), PreferredSlotId (nullable FK), all DR-002 columns |
| CREATE | `Modules/Scheduling/Configuration/AppointmentSlotConfiguration.cs` | UseXminAsConcurrencyToken, gen_random_uuid default, composite index (StartDateTime, Status) |
| CREATE | `Modules/Scheduling/Configuration/AppointmentConfiguration.cs` | FK constraints (Restrict/SetNull), decimal(5,4) for score, int enum conversions |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add DbSet<AppointmentSlot>, DbSet<Appointment>; ApplyConfiguration for both |
| CREATE | EF Core migration `AddAppointmentSlotAndAppointment` | AppointmentSlots + Appointments tables |

## External References
- [Npgsql EF Core — xmin as concurrency token](https://www.npgsql.org/efcore/modeling/concurrency.html)
- [EF Core — Optimistic concurrency (ConcurrencyToken)](https://learn.microsoft.com/en-us/ef/core/saving/concurrency?tabs=fluent-api)
- [EF Core — DbUpdateConcurrencyException handling](https://learn.microsoft.com/en-us/ef/core/saving/concurrency?tabs=fluent-api#resolving-concurrency-conflicts)
- [PostgreSQL — gen_random_uuid()](https://www.postgresql.org/docs/16/functions-uuid.html)
- [DR-002 — Appointment entity schema](../../../docs/design.md)
- [DR-003 — AppointmentSlot entity schema](../../../docs/design.md)
- [NFR-015 — Optimistic locking requirement](../../../docs/design.md)

## Build Commands
```bash
dotnet ef migrations add AddAppointmentSlotAndAppointment --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [x] Migration generates `AppointmentSlots` and `Appointments` tables without error
- [ ] `\d "AppointmentSlots"` in psql shows: `SlotId` (uuid PK), `StartDateTime` (timestamptz), `EndDateTime` (timestamptz), `Status` (int, default 0) — no explicit `RowVersion` column (xmin is system column)
- [ ] `\d "Appointments"` shows all DR-002 columns including `PatientId` (text FK), `SlotId` (uuid FK), `PreferredSlotId` (uuid, nullable FK), `NoShowRiskScore` (numeric(5,4)), `CreatedAt`
- [ ] `IX_AppointmentSlots_StartDateTime_Status` composite index exists in psql `\di`
- [ ] `DeleteBehavior.Restrict` on `PatientId` and `SlotId` FKs (no cascade delete)
- [ ] `DeleteBehavior.SetNull` on `PreferredSlotId` FK
- [ ] Two concurrent EF Core updates to the same `AppointmentSlot` result in `DbUpdateConcurrencyException` on the second commit (AC-4)

## Implementation Checklist
- [x] Create 4 enum files in `Modules/Scheduling/Enums/`: SlotStatus, AppointmentStatus, NoShowRiskLevel, AppointmentType
- [x] Create `AppointmentSlot.cs` with all DR-003 fields + `uint RowVersion` (xmin placeholder) + navigation collections
- [x] Create `Appointment.cs` with all DR-002 fields (PatientId as string FK, PreferredSlotId as nullable Guid) + `uint RowVersion`
- [x] Create `AppointmentSlotConfiguration.cs`: `UseXminAsConcurrencyToken()`, `gen_random_uuid()` default, composite index `(StartDateTime, Status)`
- [x] Create `AppointmentConfiguration.cs`: FK configs (Restrict/SetNull), `decimal(5,4)` for NoShowRiskScore, int enum conversions for Status/Type/RiskLevel
- [x] Add `DbSet<AppointmentSlot>` and `DbSet<Appointment>` to `PropelIQDbContext`
- [x] Register both configurations via `builder.ApplyConfiguration(...)` in `OnModelCreating`
- [x] Run `dotnet ef migrations add AddAppointmentSlotAndAppointment`
- [ ] Run `dotnet ef database update`
- [ ] Verify composite index and FK constraints in psql
- [ ] Verify `DbUpdateConcurrencyException` is raised on concurrent slot update (AC-4)
