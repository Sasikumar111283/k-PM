---
title: "Task 001 – IntakeRecord Entity + JSONB Columns + EF Core Migration"
task_id: "task_001"
story_id: "us_008"
epic: "EP-DATA-I"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 3
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_008 — IntakeRecord + ClinicalDocument Entity Scaffolding
- **Story Location:** .propel/context/tasks/EP-DATA-I/us_008/us_008.md
- **Acceptance Criteria:**
  - AC-1: EF Core migration for IntakeRecord is applied → `IntakeRecords` table contains: `IntakeId` (UUID PK), `AppointmentId` (FK → Appointments), `Source` (enum: AI/Manual stored as int), `Vitals` (JSONB), `MedicalHistory` (JSONB), `Medications` (JSONB), `Allergies` (JSONB), `IsConfirmedByPatient` (bool, default false), `SubmittedAt`, `LastEditedAt`.
  - AC-3: IntakeRecord inserted with `Source = AI` and `IsConfirmedByPatient = false` → data layer stores exactly these values with no automatic confirmation side-effect.
  - AC-4: JSONB columns (Vitals, MedicalHistory, Medications, Allergies) round-trip arbitrary nested JSON without data loss or type coercion.
- **Edge Cases:**
  - `AppointmentId` references a deleted Appointment → `DeleteBehavior.Restrict` on FK prevents Appointment deletion when a linked IntakeRecord exists; the application layer must handle this explicitly (no silent cascade).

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

> **JSONB column strategy (AC-4):** Npgsql supports native JSONB mapping. For Phase 1 scaffold, `Vitals`, `MedicalHistory`, `Medications`, and `Allergies` are mapped as `string` properties with `.HasColumnType("jsonb")`. The PostgreSQL JSONB type stores JSON in a binary decomposed format, enabling full round-trip fidelity for nested structures without coercion. Type coercion errors are avoided by using `jsonb` over `json` (jsonb validates and normalises; json is raw text). EF Core writes the C# string value directly; PostgreSQL validates it as valid JSON on write.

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
Create the `IntakeRecord` domain entity with a `IntakeSource` enum and EF Core configuration mapping all DR-004 fields, including four JSONB columns for AI-extracted clinical data. Generate the migration that creates the `IntakeRecords` table with proper FK constraint and column types.

Key design decisions:
1. **JSONB columns as `string`** — `Vitals`, `MedicalHistory`, `Medications`, and `Allergies` are `string?` properties configured with `.HasColumnType("jsonb")`. The `jsonb` PostgreSQL type stores JSON in binary form (not raw text), validates JSON structure on write, and supports efficient indexing — ensuring AC-4 round-trip fidelity. Application services are responsible for serialising/deserialising the JSON payload.
2. **`IntakeSource` enum as int** — `AI = 0, Manual = 1` stored as integer. Avoids PostgreSQL custom enum type migration complexity. Consistent with established pattern from `SlotStatus` and `AppointmentStatus`.
3. **`IsConfirmedByPatient` default false** — Enforced at the DB column level via `HasDefaultValue(false)`. This satisfies AC-3: AI-sourced intakes are stored unconfirmed until the patient explicitly reviews and confirms (EP-004 feature story). No trigger or computed column changes this value automatically.
4. **`AppointmentId` FK with `DeleteBehavior.Restrict`** — An Appointment cannot be deleted while a linked IntakeRecord exists. The application layer must archive or unlink the IntakeRecord before deleting the parent Appointment.
5. **`SubmittedAt` and `LastEditedAt`** — Both are `DateTime` (UTC). `SubmittedAt` is set at insert time; `LastEditedAt` is updated by the application layer on every edit (no DB trigger). No auto-update column is defined at the DB level (consistent with design.md; application owns timestamps).
6. **Module placement** — IntakeRecord belongs in `Modules/ClinicalIntelligence/` as it captures patient clinical data for AI processing (EP-004, EP-006).

## Dependent Tasks
- **us_007/task_002** — `Appointments` table must exist (AppointmentId FK target).
- **us_005/task_002** — `MigrationService` auto-apply configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/IntakeSource.cs` | Backend — IntakeSource enum: AI=0, Manual=1 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/IntakeRecord.cs` | Backend — IntakeRecord entity with all DR-004 fields |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/IntakeRecordConfiguration.cs` | Backend — IEntityTypeConfiguration: JSONB columns, UUID default, FK Restrict |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add DbSet<IntakeRecord>; register IntakeRecordConfiguration |
| CREATE | EF Core migration `AddIntakeRecord` | Database — IntakeRecords table |

## Implementation Plan

1. **Create `IntakeSource` enum**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/IntakeSource.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

   public enum IntakeSource
   {
       AI = 0,
       Manual = 1
   }
   ```

2. **Create `IntakeRecord` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/IntakeRecord.cs
   using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   using PropelIQ.Api.Modules.Scheduling.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   public class IntakeRecord
   {
       public Guid IntakeId { get; set; } = Guid.NewGuid();
       public Guid AppointmentId { get; set; }
       public IntakeSource Source { get; set; }
       public string? Vitals { get; set; }           // JSONB: { "temperature": ..., "bp": ... }
       public string? MedicalHistory { get; set; }   // JSONB
       public string? Medications { get; set; }       // JSONB
       public string? Allergies { get; set; }         // JSONB
       public bool IsConfirmedByPatient { get; set; } = false;
       public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
       public DateTime LastEditedAt { get; set; } = DateTime.UtcNow;

       // Navigation
       public Appointment Appointment { get; set; } = null!;
   }
   ```

3. **Create `IntakeRecordConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/IntakeRecordConfiguration.cs
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;
   using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

   public class IntakeRecordConfiguration : IEntityTypeConfiguration<IntakeRecord>
   {
       public void Configure(EntityTypeBuilder<IntakeRecord> builder)
       {
           builder.HasKey(i => i.IntakeId);

           builder.Property(i => i.IntakeId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(i => i.Source)
               .HasConversion<int>();

           // JSONB columns — PostgreSQL binary JSON, validates on write (AC-4)
           builder.Property(i => i.Vitals)
               .HasColumnType("jsonb")
               .IsRequired(false);

           builder.Property(i => i.MedicalHistory)
               .HasColumnType("jsonb")
               .IsRequired(false);

           builder.Property(i => i.Medications)
               .HasColumnType("jsonb")
               .IsRequired(false);

           builder.Property(i => i.Allergies)
               .HasColumnType("jsonb")
               .IsRequired(false);

           // Default false at DB level — no automatic confirmation (AC-3)
           builder.Property(i => i.IsConfirmedByPatient)
               .HasDefaultValue(false);

           // FK: AppointmentId → Appointments (Restrict — cannot delete parent while child exists)
           builder.HasOne(i => i.Appointment)
               .WithOne()
               .HasForeignKey<IntakeRecord>(i => i.AppointmentId)
               .OnDelete(DeleteBehavior.Restrict);
       }
   }
   ```

4. **Register DbSet and configuration in `PropelIQDbContext`**
   ```csharp
   // Add to PropelIQDbContext:
   public DbSet<IntakeRecord> IntakeRecords => Set<IntakeRecord>();

   // In OnModelCreating:
   builder.ApplyConfiguration(new IntakeRecordConfiguration());
   ```

5. **Generate and apply migration**
   ```bash
   dotnet ef migrations add AddIntakeRecord --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migration creates `IntakeRecords` table with:
   - `IntakeId` (uuid PK, gen_random_uuid())
   - `AppointmentId` (uuid FK → Appointments, NOT NULL, RESTRICT on parent delete)
   - `Source` (integer NOT NULL)
   - `Vitals`, `MedicalHistory`, `Medications`, `Allergies` (jsonb, nullable)
   - `IsConfirmedByPatient` (boolean, default false, NOT NULL)
   - `SubmittedAt`, `LastEditedAt` (timestamptz, NOT NULL)

6. **Smoke test JSON round-trip (AC-4)**
   After migration:
   ```sql
   INSERT INTO "IntakeRecords" ("IntakeId", "AppointmentId", "Source", "Vitals", "IsConfirmedByPatient", "SubmittedAt", "LastEditedAt")
   VALUES (
       gen_random_uuid(),
       '<existing-appointment-id>',
       0,
       '{"temperature": 37.2, "bp": {"systolic": 120, "diastolic": 80}, "tags": ["normal"]}',
       false,
       NOW(),
       NOW()
   );

   SELECT "Vitals"->>'temperature', "Vitals"->'bp'->>'systolic' FROM "IntakeRecords" LIMIT 1;
   -- Expected: "37.2", "120"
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
│           ├── ClinicalIntelligence/             ← CREATE
│           │   ├── Entities/
│           │   ├── Enums/
│           │   └── Configuration/
│           └── Scheduling/
│               └── Entities/
│                   └── Appointment.cs            ← from us_007 (FK target)
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/ClinicalIntelligence/Enums/IntakeSource.cs` | AI=0, Manual=1 |
| CREATE | `Modules/ClinicalIntelligence/Entities/IntakeRecord.cs` | All DR-004 fields; 4 JSONB string? properties; IsConfirmedByPatient=false default |
| CREATE | `Modules/ClinicalIntelligence/Configuration/IntakeRecordConfiguration.cs` | HasColumnType("jsonb") for 4 columns, HasDefaultValue(false) for flag, HasOne→WithOne Restrict FK |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add `DbSet<IntakeRecord>`, `ApplyConfiguration(new IntakeRecordConfiguration())` |
| CREATE | EF Core migration `AddIntakeRecord` | IntakeRecords table |

## External References
- [Npgsql EF Core — JSON/JSONB mapping](https://www.npgsql.org/efcore/mapping/json.html)
- [PostgreSQL — JSONB type](https://www.postgresql.org/docs/16/datatype-json.html)
- [EF Core — HasDefaultValue](https://learn.microsoft.com/en-us/ef/core/modeling/generated-properties?tabs=fluent-api)
- [DR-004 — IntakeRecord entity schema](../../../docs/design.md)

## Build Commands
```bash
dotnet ef migrations add AddIntakeRecord --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [x] Migration generates `IntakeRecords` table without error
- [ ] `\d "IntakeRecords"` in psql shows: `IntakeId` (uuid PK), `AppointmentId` (uuid FK), `Source` (int), `Vitals`/`MedicalHistory`/`Medications`/`Allergies` (jsonb, nullable), `IsConfirmedByPatient` (bool, default false), `SubmittedAt` (timestamptz), `LastEditedAt` (timestamptz)
- [ ] FK to `Appointments` exists and is RESTRICT on delete
- [ ] JSONB insert with nested JSON succeeds and JSON path query returns correct values (AC-4)
- [ ] Inserting an IntakeRecord with `Source=0` and `IsConfirmedByPatient=false` retrieves correctly without modification (AC-3)

## Implementation Checklist
- [x] Create `Modules/ClinicalIntelligence/Enums/IntakeSource.cs` (AI=0, Manual=1)
- [x] Create `IntakeRecord.cs` with all DR-004 fields: IntakeId (Guid), AppointmentId (Guid FK), Source (IntakeSource), 4 JSONB string? properties, IsConfirmedByPatient (bool default false), SubmittedAt, LastEditedAt
- [x] Create `IntakeRecordConfiguration.cs`: `.HasColumnType("jsonb")` on 4 JSONB columns, `.HasDefaultValue(false)` on `IsConfirmedByPatient`, `HasOne→WithOne` with `DeleteBehavior.Restrict`
- [x] Add `DbSet<IntakeRecord>` and `ApplyConfiguration` to `PropelIQDbContext`
- [x] Run `dotnet ef migrations add AddIntakeRecord`
- [ ] Run `dotnet ef database update`
- [ ] Verify JSONB round-trip: insert nested JSON, query with `->` and `->>` operators
- [ ] Verify FK RESTRICT: attempt to delete Appointment with linked IntakeRecord → DB error
