---
title: "Task 002 – ClinicalConflict + MedicalCodeSuggestion Entities + Multiple FKs + Migrations"
task_id: "task_002"
story_id: "us_009"
epic: "EP-DATA-I"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_009 — PatientClinicalDataPoint + ClinicalConflict + MedicalCodeSuggestion Scaffolding
- **Story Location:** .propel/context/tasks/EP-DATA-I/us_009/us_009.md
- **Acceptance Criteria:**
  - AC-2: EF Core migration for ClinicalConflict applied → `ClinicalConflicts` table contains: `ConflictId` (UUID PK), `PatientId` (FK → AspNetUsers), `ConflictType` (enum: MedicationInteraction/DiagnosisContradiction), `Severity` (enum: Critical/High), `DataPointId_A` (FK → PatientClinicalDataPoints), `DataPointId_B` (FK → PatientClinicalDataPoints), `DetectedAt`, `IsAcknowledged` (bool), `AcknowledgedBy` (nullable FK → AspNetUsers).
  - AC-3: EF Core migration for MedicalCodeSuggestion applied → `MedicalCodeSuggestions` table contains: `SuggestionId` (UUID PK), `PatientId` (FK), `CodeType` (enum: ICD10/CPT), `CodeValue`, `CodeDescription`, `ConfidenceScore` (decimal 0–1), `SourceDocumentId` (FK → ClinicalDocuments), `ExtractedTextSnippet`, `StaffAction` (enum: Pending/Accepted/Rejected/Substituted), `StaffSubstituteCode` (nullable), `ReviewedBy` (nullable FK → AspNetUsers), `ReviewedAt` (nullable).
- **Edge Cases:**
  - No specific edge cases defined in us_009 for these two entities beyond those covered by AC-2 and AC-3.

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

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Indirect — ClinicalConflict is populated by AI conflict detection (AIR-004); MedicalCodeSuggestion by AI code extraction (EP-007) |
| **AIR Requirements** | AIR-004 (conflict detection schema — stores detected conflicts for surfacing in 360° view) |
| **AI Pattern** | Schema scaffold only; AI populates these tables via EP-007 services |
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
Create the `ClinicalConflict` and `MedicalCodeSuggestion` domain entities with EF Core configurations and generate two separate migrations. Both entities contain multiple foreign keys to `AspNetUsers` and `PatientClinicalDataPoints`, requiring explicit EF Core relationship disambiguation.

Key design decisions:

**ClinicalConflict:**
1. **Dual FK to `PatientClinicalDataPoints`** — `DataPointId_A` and `DataPointId_B` both reference the same principal table. EF Core requires explicit `HasOne/WithMany` with `.HasForeignKey<ClinicalConflict>(c => c.DataPointId_A)` and separately for `DataPointId_B` with distinct navigation properties (`DataPointA` and `DataPointB`). `DeleteBehavior.NoAction` on both — deleting a `PatientClinicalDataPoint` that is part of an active conflict must be handled at the application layer, not via cascade.
2. **`AcknowledgedBy` nullable FK → `AspNetUsers`** — Staff who acknowledged the conflict. `IsRequired(false)` + `DeleteBehavior.NoAction` (cannot cascade-null a staff deletion into conflict records; application layer must handle).
3. **`PatientId` FK** — `DeleteBehavior.Restrict` (patient record cannot be deleted with outstanding conflicts — HIPAA audit requirement).
4. **`ConflictType` and `Severity` as int enums** — `MedicationInteraction = 0, DiagnosisContradiction = 1` and `Critical = 0, High = 1`.

**MedicalCodeSuggestion:**
1. **`StaffAction` enum as int** — `Pending = 0, Accepted = 1, Rejected = 2, Substituted = 3`. Default `Pending` set at DB column level.
2. **`CodeType` enum as int** — `ICD10 = 0, CPT = 1`.
3. **`ConfidenceScore` as `decimal(5,4)`** — Same precision pattern as `NoShowRiskScore` in `Appointment` — stores AI confidence 0.0000–1.0000.
4. **`ReviewedBy` and `ReviewedAt` nullable** — Set when Staff takes action; null until then. FK `AcknowledgedBy` uses `DeleteBehavior.NoAction` (same reasoning as ClinicalConflict).
5. **`StaffSubstituteCode` nullable string** — Only populated when `StaffAction = Substituted`. No DB constraint enforces this — application service validates.
6. **Two separate migrations** — `AddClinicalConflict` then `AddMedicalCodeSuggestion`. Keeping them separate allows future rollback of one without affecting the other.

## Dependent Tasks
- **us_009/task_001** — `PatientClinicalDataPoints` table must exist (DataPointId_A/B FK targets for ClinicalConflict).
- **us_008/task_002** — `ClinicalDocuments` table must exist (SourceDocumentId FK for MedicalCodeSuggestion).
- **us_007/task_001** — `AspNetUsers` must exist (PatientId, AcknowledgedBy, ReviewedBy FKs).
- **us_005/task_002** — `MigrationService` auto-apply configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/ConflictType.cs` | Backend — MedicationInteraction=0, DiagnosisContradiction=1 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/ConflictSeverity.cs` | Backend — Critical=0, High=1 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/MedicalCodeType.cs` | Backend — ICD10=0, CPT=1 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/StaffCodeAction.cs` | Backend — Pending=0, Accepted=1, Rejected=2, Substituted=3 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/ClinicalConflict.cs` | Backend — ClinicalConflict entity with dual DataPoint FKs |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/MedicalCodeSuggestion.cs` | Backend — MedicalCodeSuggestion entity with nullable review fields |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/ClinicalConflictConfiguration.cs` | Backend — Explicit dual-FK config; NoAction on DataPoint FKs |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/MedicalCodeSuggestionConfiguration.cs` | Backend — decimal(5,4) ConfidenceScore; nullable ReviewedBy FK |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add both DbSets; register both configurations |
| CREATE | EF Core migration `AddClinicalConflict` | Database — ClinicalConflicts table |
| CREATE | EF Core migration `AddMedicalCodeSuggestion` | Database — MedicalCodeSuggestions table |

## Implementation Plan

1. **Create enums**
   ```csharp
   // ConflictType.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   public enum ConflictType { MedicationInteraction = 0, DiagnosisContradiction = 1 }

   // ConflictSeverity.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   public enum ConflictSeverity { Critical = 0, High = 1 }

   // MedicalCodeType.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   public enum MedicalCodeType { ICD10 = 0, CPT = 1 }

   // StaffCodeAction.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   public enum StaffCodeAction { Pending = 0, Accepted = 1, Rejected = 2, Substituted = 3 }
   ```

2. **Create `ClinicalConflict` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/ClinicalConflict.cs
   using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   public class ClinicalConflict
   {
       public Guid ConflictId { get; set; } = Guid.NewGuid();
       public string PatientId { get; set; } = string.Empty;       // FK → AspNetUsers.Id
       public ConflictType ConflictType { get; set; }
       public ConflictSeverity Severity { get; set; }
       public Guid DataPointId_A { get; set; }                     // FK → PatientClinicalDataPoints
       public Guid DataPointId_B { get; set; }                     // FK → PatientClinicalDataPoints
       public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
       public bool IsAcknowledged { get; set; } = false;
       public string? AcknowledgedBy { get; set; }                 // nullable FK → AspNetUsers.Id

       // Navigation
       public AppUser Patient { get; set; } = null!;
       public PatientClinicalDataPoint DataPointA { get; set; } = null!;
       public PatientClinicalDataPoint DataPointB { get; set; } = null!;
       public AppUser? Acknowledger { get; set; }
   }
   ```

3. **Create `ClinicalConflictConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/ClinicalConflictConfiguration.cs
   public class ClinicalConflictConfiguration : IEntityTypeConfiguration<ClinicalConflict>
   {
       public void Configure(EntityTypeBuilder<ClinicalConflict> builder)
       {
           builder.HasKey(c => c.ConflictId);

           builder.Property(c => c.ConflictId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(c => c.ConflictType)
               .HasConversion<int>();

           builder.Property(c => c.Severity)
               .HasConversion<int>();

           // FK: PatientId → AspNetUsers (Restrict — patient cannot be deleted with active conflicts)
           builder.HasOne(c => c.Patient)
               .WithMany()
               .HasForeignKey(c => c.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

           // FK: DataPointId_A → PatientClinicalDataPoints (explicit nav = DataPointA)
           // NoAction: application layer must resolve conflicts before deleting data points
           builder.HasOne(c => c.DataPointA)
               .WithMany()
               .HasForeignKey(c => c.DataPointId_A)
               .OnDelete(DeleteBehavior.NoAction);

           // FK: DataPointId_B → PatientClinicalDataPoints (explicit nav = DataPointB)
           builder.HasOne(c => c.DataPointB)
               .WithMany()
               .HasForeignKey(c => c.DataPointId_B)
               .OnDelete(DeleteBehavior.NoAction);

           // FK: AcknowledgedBy → AspNetUsers (nullable)
           builder.HasOne(c => c.Acknowledger)
               .WithMany()
               .HasForeignKey(c => c.AcknowledgedBy)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.NoAction);
       }
   }
   ```

4. **Create `MedicalCodeSuggestion` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/MedicalCodeSuggestion.cs
   using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   public class MedicalCodeSuggestion
   {
       public Guid SuggestionId { get; set; } = Guid.NewGuid();
       public string PatientId { get; set; } = string.Empty;       // FK → AspNetUsers.Id
       public Guid SourceDocumentId { get; set; }                   // FK → ClinicalDocuments
       public MedicalCodeType CodeType { get; set; }
       public string CodeValue { get; set; } = string.Empty;
       public string CodeDescription { get; set; } = string.Empty;
       public decimal ConfidenceScore { get; set; }                 // 0.0000–1.0000
       public string ExtractedTextSnippet { get; set; } = string.Empty;
       public StaffCodeAction StaffAction { get; set; } = StaffCodeAction.Pending;
       public string? StaffSubstituteCode { get; set; }            // nullable — set when Substituted
       public string? ReviewedBy { get; set; }                     // nullable FK → AspNetUsers.Id
       public DateTime? ReviewedAt { get; set; }                   // nullable — set on review

       // Navigation
       public AppUser Patient { get; set; } = null!;
       public ClinicalDocument SourceDocument { get; set; } = null!;
       public AppUser? Reviewer { get; set; }
   }
   ```

5. **Create `MedicalCodeSuggestionConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/MedicalCodeSuggestionConfiguration.cs
   public class MedicalCodeSuggestionConfiguration : IEntityTypeConfiguration<MedicalCodeSuggestion>
   {
       public void Configure(EntityTypeBuilder<MedicalCodeSuggestion> builder)
       {
           builder.HasKey(s => s.SuggestionId);

           builder.Property(s => s.SuggestionId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(s => s.CodeType)
               .HasConversion<int>();

           builder.Property(s => s.StaffAction)
               .HasConversion<int>()
               .HasDefaultValue(StaffCodeAction.Pending);

           // AI confidence: 0.0000–1.0000 (4 decimal places, consistent with NoShowRiskScore)
           builder.Property(s => s.ConfidenceScore)
               .HasColumnType("decimal(5,4)");

           builder.Property(s => s.CodeValue)
               .HasMaxLength(64)
               .IsRequired();

           builder.Property(s => s.CodeDescription)
               .HasMaxLength(512)
               .IsRequired();

           builder.Property(s => s.StaffSubstituteCode)
               .HasMaxLength(64)
               .IsRequired(false);

           builder.Property(s => s.ReviewedAt)
               .IsRequired(false);

           // FK: PatientId → AspNetUsers
           builder.HasOne(s => s.Patient)
               .WithMany()
               .HasForeignKey(s => s.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

           // FK: SourceDocumentId → ClinicalDocuments
           builder.HasOne(s => s.SourceDocument)
               .WithMany()
               .HasForeignKey(s => s.SourceDocumentId)
               .OnDelete(DeleteBehavior.Restrict);

           // FK: ReviewedBy → AspNetUsers (nullable)
           builder.HasOne(s => s.Reviewer)
               .WithMany()
               .HasForeignKey(s => s.ReviewedBy)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.NoAction);
       }
   }
   ```

6. **Register DbSets and configurations in `PropelIQDbContext`**
   ```csharp
   public DbSet<ClinicalConflict> ClinicalConflicts => Set<ClinicalConflict>();
   public DbSet<MedicalCodeSuggestion> MedicalCodeSuggestions => Set<MedicalCodeSuggestion>();

   // In OnModelCreating:
   builder.ApplyConfiguration(new ClinicalConflictConfiguration());
   builder.ApplyConfiguration(new MedicalCodeSuggestionConfiguration());
   ```

7. **Generate and apply migrations**
   ```bash
   # First migration — ClinicalConflict depends on PatientClinicalDataPoints (task_001)
   dotnet ef migrations add AddClinicalConflict --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api

   # Second migration — MedicalCodeSuggestion depends on ClinicalDocuments (us_008) + AspNetUsers (us_007)
   dotnet ef migrations add AddMedicalCodeSuggestion --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```

8. **Validate dual FK and nullable columns in psql**
   ```sql
   -- ClinicalConflicts: verify dual FK to PatientClinicalDataPoints
   SELECT conname, a.attname FROM pg_constraint c
   JOIN pg_attribute a ON a.attnum = ANY(c.conkey) AND a.attrelid = c.conrelid
   WHERE conrelid = '"ClinicalConflicts"'::regclass AND contype = 'f';
   -- Expected: 4 FKs — PatientId, DataPointId_A, DataPointId_B, AcknowledgedBy

   -- MedicalCodeSuggestions: verify ConfidenceScore precision
   SELECT column_name, numeric_precision, numeric_scale FROM information_schema.columns
   WHERE table_name = 'MedicalCodeSuggestions' AND column_name = 'ConfidenceScore';
   -- Expected: numeric_precision=5, numeric_scale=4

   -- Verify nullable columns: ReviewedBy, ReviewedAt, StaffSubstituteCode all allow NULL
   SELECT column_name, is_nullable FROM information_schema.columns
   WHERE table_name = 'MedicalCodeSuggestions' AND column_name IN ('ReviewedBy', 'ReviewedAt', 'StaffSubstituteCode');
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs          ← MODIFY: add DbSets + configurations
│       └── Modules/
│           └── ClinicalIntelligence/
│               ├── Entities/
│               │   ├── IntakeRecord.cs           ← from us_008/task_001
│               │   ├── ClinicalDocument.cs       ← from us_008/task_002
│               │   └── PatientClinicalDataPoint.cs ← from us_009/task_001 (FK target)
│               ├── Enums/
│               │   ├── IntakeSource.cs
│               │   ├── DocumentProcessingStatus.cs
│               │   └── DataCategory.cs           ← from us_009/task_001
│               └── Configuration/
│                   ├── IntakeRecordConfiguration.cs
│                   ├── ClinicalDocumentConfiguration.cs
│                   └── PatientClinicalDataPointConfiguration.cs ← from us_009/task_001
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/ClinicalIntelligence/Enums/ConflictType.cs` | MedicationInteraction=0, DiagnosisContradiction=1 |
| CREATE | `Modules/ClinicalIntelligence/Enums/ConflictSeverity.cs` | Critical=0, High=1 |
| CREATE | `Modules/ClinicalIntelligence/Enums/MedicalCodeType.cs` | ICD10=0, CPT=1 |
| CREATE | `Modules/ClinicalIntelligence/Enums/StaffCodeAction.cs` | Pending=0, Accepted=1, Rejected=2, Substituted=3 |
| CREATE | `Modules/ClinicalIntelligence/Entities/ClinicalConflict.cs` | All DR-007 fields; DataPointId_A + DataPointId_B dual FKs; AcknowledgedBy nullable FK |
| CREATE | `Modules/ClinicalIntelligence/Entities/MedicalCodeSuggestion.cs` | All DR-008 fields; ConfidenceScore decimal; ReviewedBy/ReviewedAt/StaffSubstituteCode nullable |
| CREATE | `Modules/ClinicalIntelligence/Configuration/ClinicalConflictConfiguration.cs` | 4 explicit FK relationships; Restrict on PatientId; NoAction on DataPoint A/B + AcknowledgedBy |
| CREATE | `Modules/ClinicalIntelligence/Configuration/MedicalCodeSuggestionConfiguration.cs` | decimal(5,4) on ConfidenceScore; Restrict on PatientId+SourceDocumentId; NoAction on ReviewedBy; HasDefaultValue(Pending) on StaffAction |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add `DbSet<ClinicalConflict>`, `DbSet<MedicalCodeSuggestion>`, both `ApplyConfiguration` calls |
| CREATE | EF Core migration `AddClinicalConflict` | ClinicalConflicts table |
| CREATE | EF Core migration `AddMedicalCodeSuggestion` | MedicalCodeSuggestions table |

## External References
- [EF Core — Multiple relationships to same principal](https://learn.microsoft.com/en-us/ef/core/modeling/relationships#multiple-relationships-between-the-same-types)
- [EF Core — DeleteBehavior options](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.deletebehavior)
- [DR-007 — ClinicalConflict schema](../../../docs/design.md)
- [DR-008 — MedicalCodeSuggestion schema](../../../docs/design.md)
- [AIR-004 — AI conflict detection requirement](../../../docs/design.md)

## Build Commands
```bash
dotnet ef migrations add AddClinicalConflict --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet ef migrations add AddMedicalCodeSuggestion --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0 — no EF Core FK ambiguity errors
- [ ] `ClinicalConflicts` migration applied; psql `\d "ClinicalConflicts"` shows 4 FK columns
- [x] `ClinicalConflicts` has `DataPointId_A` and `DataPointId_B` with separate FK constraints both pointing to `PatientClinicalDataPoints`
- [x] `AcknowledgedBy` is nullable; no NOT NULL constraint
- [ ] `MedicalCodeSuggestions` migration applied; `ConfidenceScore` is `numeric(5,4)`
- [x] `ReviewedBy`, `ReviewedAt`, `StaffSubstituteCode` are all nullable in `MedicalCodeSuggestions`
- [x] `StaffAction` default value is `0` (Pending) in `MedicalCodeSuggestions`
- [x] FK RESTRICT on `PatientId` for both tables
- [x] FK NoAction on DataPointId_A, DataPointId_B (ClinicalConflict) and ReviewedBy (MedicalCodeSuggestion)

## Implementation Checklist
- [x] Create 4 enum files: ConflictType, ConflictSeverity, MedicalCodeType, StaffCodeAction
- [x] Create `ClinicalConflict.cs` with all DR-007 fields: DataPointId_A + DataPointId_B (Guid FKs), AcknowledgedBy (string? FK); navigation props DataPointA, DataPointB (PatientClinicalDataPoint), Acknowledger (AppUser?)
- [x] Create `ClinicalConflictConfiguration.cs`: explicit 4 FK relationships; Restrict on PatientId; NoAction on both DataPoint FKs and AcknowledgedBy
- [x] Create `MedicalCodeSuggestion.cs` with all DR-008 fields: ConfidenceScore (decimal), StaffSubstituteCode (string?), ReviewedBy (string? FK), ReviewedAt (DateTime?)
- [x] Create `MedicalCodeSuggestionConfiguration.cs`: `HasColumnType("decimal(5,4)")` on ConfidenceScore; `HasDefaultValue(StaffCodeAction.Pending)` on StaffAction; Restrict on PatientId+SourceDocumentId; NoAction on ReviewedBy
- [x] Add both `DbSet<T>` properties and both `ApplyConfiguration` calls to `PropelIQDbContext`
- [ ] Run `dotnet ef migrations add AddClinicalConflict` → `dotnet ef database update` *(migration add done; db update blocked by `28P01` credentials)*
- [ ] Run `dotnet ef migrations add AddMedicalCodeSuggestion` → `dotnet ef database update` *(migration add done; db update blocked by `28P01` credentials)*
