---
title: "Task 002 – ClinicalDocument Entity + Dual AppUser FKs + Processing Status + EF Core Migration"
task_id: "task_002"
story_id: "us_008"
epic: "EP-DATA-I"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 3
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_008 — IntakeRecord + ClinicalDocument Entity Scaffolding
- **Story Location:** .propel/context/tasks/EP-DATA-I/us_008/us_008.md
- **Acceptance Criteria:**
  - AC-2: EF Core migration for ClinicalDocument is applied → `ClinicalDocuments` table contains: `DocumentId` (UUID PK), `PatientId` (FK → AspNetUsers), `FileName`, `FileSizeBytes`, `StoragePath` (encrypted column placeholder), `UploadedBy` (FK → AspNetUsers), `UploadedAt`, `ProcessingStatus` (enum: Queued/Processing/Completed/Failed), `ProcessingCompletedAt` (nullable).
- **Edge Cases:**
  - `ProcessingStatus` stuck at `Processing` after a crash → A Hangfire cleanup job (implemented in EP-007 feature story) detects documents with `ProcessingStatus = Processing` for >15 minutes and transitions them to `Failed` with a structured log entry. The data layer scaffold in this task creates the column; the Hangfire cleanup job is out of scope here.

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
Create the `ClinicalDocument` domain entity with a `DocumentProcessingStatus` enum and EF Core configuration mapping all DR-005 fields. The entity has two foreign keys to `AspNetUsers` (`PatientId` and `UploadedBy`) which requires explicit navigation property naming to avoid EF Core relationship ambiguity. Generate the migration that creates the `ClinicalDocuments` table.

Key design decisions:
1. **Dual `AppUser` FKs** — `PatientId` and `UploadedBy` both reference `AspNetUsers.Id` (which is a `string` type in ASP.NET Core Identity). EF Core cannot auto-detect which FK belongs to which navigation property when two FKs point to the same principal entity. Therefore, both relationships are configured explicitly via `.HasOne()` with `.HasForeignKey<ClinicalDocument>()` and distinct navigation property names (`Patient` and `Uploader`). Without this explicit configuration, EF Core throws `InvalidOperationException` during model building.
2. **`StoragePath` as encrypted placeholder** — `StoragePath` is a `string` column that will hold the encrypted cloud storage path (e.g., Azure Blob URI). In this scaffold task, it is a plain `text` column with a database comment marking it as PHI requiring AES-256 encryption at the application layer before write. Actual encryption (via `IEncryptionService`) is implemented in the document upload service (EP-007). Storing the unencrypted path in Phase 1 is acceptable because no real data is inserted at this stage — the table is empty.
3. **`DocumentProcessingStatus` enum as int** — `Queued = 0, Processing = 1, Completed = 2, Failed = 3`. Stored as integer. The processing lifecycle is: Queued → Processing → Completed|Failed. The Hangfire cleanup job (EP-007) handles the stale `Processing` → `Failed` transition.
4. **`ProcessingCompletedAt` nullable** — Null when status is Queued or Processing; set by the document processor on completion or failure.
5. **`UploadedBy` FK delete behaviour** — `DeleteBehavior.Restrict` on both `PatientId` and `UploadedBy` FKs. Staff members and patients cannot be deleted while they have associated documents. This is consistent with the HIPAA audit trail requirement (DR-009) and prevents orphaned documents.
6. **`FileSizeBytes` as `long`** — Documents may exceed 2GB in pathological cases (large imaging files); `int` (max ~2.1 billion bytes) would overflow. Using `long` maps to PostgreSQL `bigint`.

## Dependent Tasks
- **us_007/task_001** — `AspNetUsers` table (`AppUser`) must exist as FK target for both `PatientId` and `UploadedBy`.
- **us_005/task_002** — `MigrationService` auto-apply configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/DocumentProcessingStatus.cs` | Backend — DocumentProcessingStatus enum: Queued=0, Processing=1, Completed=2, Failed=3 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/ClinicalDocument.cs` | Backend — ClinicalDocument entity with all DR-005 fields |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/ClinicalDocumentConfiguration.cs` | Backend — IEntityTypeConfiguration: dual AppUser FKs, StoragePath comment |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add DbSet<ClinicalDocument>; register ClinicalDocumentConfiguration |
| CREATE | EF Core migration `AddClinicalDocument` | Database — ClinicalDocuments table |

## Implementation Plan

1. **Create `DocumentProcessingStatus` enum**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/DocumentProcessingStatus.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

   public enum DocumentProcessingStatus
   {
       Queued = 0,
       Processing = 1,
       Completed = 2,
       Failed = 3
   }
   ```

2. **Create `ClinicalDocument` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/ClinicalDocument.cs
   using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   public class ClinicalDocument
   {
       public Guid DocumentId { get; set; } = Guid.NewGuid();
       public string PatientId { get; set; } = string.Empty;    // FK → AspNetUsers.Id (string)
       public string FileName { get; set; } = string.Empty;
       public long FileSizeBytes { get; set; }                   // bigint — supports large files
       // PHI: application layer MUST encrypt with AES-256 before writing to this column
       public string StoragePath { get; set; } = string.Empty;
       public string UploadedBy { get; set; } = string.Empty;   // FK → AspNetUsers.Id (string)
       public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
       public DocumentProcessingStatus ProcessingStatus { get; set; } = DocumentProcessingStatus.Queued;
       public DateTime? ProcessingCompletedAt { get; set; }      // null until Completed or Failed

       // Navigation — distinct names required to disambiguate dual FK to AppUser
       public AppUser Patient { get; set; } = null!;
       public AppUser Uploader { get; set; } = null!;
   }
   ```

3. **Create `ClinicalDocumentConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/ClinicalDocumentConfiguration.cs
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;
   using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

   public class ClinicalDocumentConfiguration : IEntityTypeConfiguration<ClinicalDocument>
   {
       public void Configure(EntityTypeBuilder<ClinicalDocument> builder)
       {
           builder.HasKey(d => d.DocumentId);

           builder.Property(d => d.DocumentId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(d => d.FileName)
               .HasMaxLength(512)
               .IsRequired();

           // PHI column: encrypted at application layer (AES-256) before insert
           // Encryption implemented in document upload service (EP-007)
           builder.Property(d => d.StoragePath)
               .HasColumnType("text")
               .HasComment("PHI: AES-256 encrypted by application layer before write. Plaintext MUST NOT be inserted.")
               .IsRequired();

           builder.Property(d => d.ProcessingStatus)
               .HasConversion<int>()
               .HasDefaultValue(DocumentProcessingStatus.Queued);

           builder.Property(d => d.ProcessingCompletedAt)
               .IsRequired(false);

           // FK: PatientId → AspNetUsers (explicit — avoids EF Core FK ambiguity with dual relationship)
           builder.HasOne(d => d.Patient)
               .WithMany()
               .HasForeignKey(d => d.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

           // FK: UploadedBy → AspNetUsers (separate navigation property 'Uploader')
           builder.HasOne(d => d.Uploader)
               .WithMany()
               .HasForeignKey(d => d.UploadedBy)
               .OnDelete(DeleteBehavior.Restrict);
       }
   }
   ```

4. **Register DbSet and configuration in `PropelIQDbContext`**
   ```csharp
   // Add to PropelIQDbContext:
   public DbSet<ClinicalDocument> ClinicalDocuments => Set<ClinicalDocument>();

   // In OnModelCreating:
   builder.ApplyConfiguration(new ClinicalDocumentConfiguration());
   ```

5. **Generate and apply migration**
   ```bash
   dotnet ef migrations add AddClinicalDocument --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migration creates `ClinicalDocuments` table with:
   - `DocumentId` (uuid PK, gen_random_uuid())
   - `PatientId` (text FK → AspNetUsers.Id, NOT NULL, RESTRICT)
   - `FileName` (varchar(512), NOT NULL)
   - `FileSizeBytes` (bigint, NOT NULL)
   - `StoragePath` (text, NOT NULL, COMMENT = PHI encryption notice)
   - `UploadedBy` (text FK → AspNetUsers.Id, NOT NULL, RESTRICT)
   - `UploadedAt` (timestamptz, NOT NULL)
   - `ProcessingStatus` (integer, NOT NULL, default 0)
   - `ProcessingCompletedAt` (timestamptz, nullable)

6. **Verify dual FK navigation in psql**
   ```sql
   -- Verify two separate FK constraints on ClinicalDocuments
   SELECT conname, confrelid::regclass, a.attname
   FROM pg_constraint c
   JOIN pg_attribute a ON a.attnum = ANY(c.conkey) AND a.attrelid = c.conrelid
   WHERE conrelid = '"ClinicalDocuments"'::regclass AND contype = 'f';
   -- Expected: two rows — one for PatientId FK, one for UploadedBy FK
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
│           ├── ClinicalIntelligence/             ← extends from task_001
│           │   ├── Entities/
│           │   │   └── IntakeRecord.cs           ← from task_001
│           │   ├── Enums/
│           │   │   └── IntakeSource.cs           ← from task_001
│           │   └── Configuration/
│           │       └── IntakeRecordConfiguration.cs ← from task_001
│           └── UserManagement/
│               └── Entities/
│                   └── AppUser.cs               ← from us_007 (dual FK target)
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/ClinicalIntelligence/Enums/DocumentProcessingStatus.cs` | Queued=0, Processing=1, Completed=2, Failed=3 |
| CREATE | `Modules/ClinicalIntelligence/Entities/ClinicalDocument.cs` | All DR-005 fields; PatientId + UploadedBy as string FKs; ProcessingCompletedAt nullable; FileSizeBytes as long |
| CREATE | `Modules/ClinicalIntelligence/Configuration/ClinicalDocumentConfiguration.cs` | Explicit dual HasOne→WithMany FK config (disambiguates two AppUser relationships); StoragePath HasComment for PHI note; HasDefaultValue(Queued) for ProcessingStatus |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add `DbSet<ClinicalDocument>`, `ApplyConfiguration(new ClinicalDocumentConfiguration())` |
| CREATE | EF Core migration `AddClinicalDocument` | ClinicalDocuments table |

## External References
- [EF Core — Multiple relationships to same principal entity](https://learn.microsoft.com/en-us/ef/core/modeling/relationships#multiple-relationships-between-the-same-types)
- [EF Core — HasComment (column comments)](https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties?tabs=fluent-api#column-comments)
- [ASP.NET Core Identity — string PK in AppUser](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-8.0)
- [DR-005 — ClinicalDocument entity schema](../../../docs/design.md)
- [NFR — HIPAA PHI encryption requirement](../../../docs/design.md)

## Build Commands
```bash
dotnet ef migrations add AddClinicalDocument --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0 — no EF Core ambiguous FK error during model building
- [x] Migration generates `ClinicalDocuments` table without error
- [ ] `\d "ClinicalDocuments"` shows all DR-005 columns including two FK columns: `PatientId` (text) and `UploadedBy` (text)
- [ ] Two separate FK constraints in `pg_constraint` — one for `PatientId`, one for `UploadedBy` — both RESTRICT on delete
- [x] `ProcessingStatus` column default is `0` (Queued)
- [x] `ProcessingCompletedAt` is nullable (no NOT NULL constraint)
- [x] `FileSizeBytes` is `bigint` (not integer)
- [x] `StoragePath` column comment contains PHI encryption notice

## Implementation Checklist
- [x] Create `Modules/ClinicalIntelligence/Enums/DocumentProcessingStatus.cs` (Queued=0, Processing=1, Completed=2, Failed=3)
- [x] Create `ClinicalDocument.cs` with all DR-005 fields: DocumentId (Guid), PatientId (string FK), FileName, FileSizeBytes (long), StoragePath, UploadedBy (string FK), UploadedAt, ProcessingStatus, ProcessingCompletedAt (nullable); navigation props `Patient` (AppUser) and `Uploader` (AppUser)
- [x] Create `ClinicalDocumentConfiguration.cs`: explicit `HasOne(d => d.Patient).WithMany().HasForeignKey(d => d.PatientId)` + `HasOne(d => d.Uploader).WithMany().HasForeignKey(d => d.UploadedBy)` — both Restrict; `HasComment` on StoragePath for PHI note; `HasConversion<int>` on ProcessingStatus
- [x] Add `DbSet<ClinicalDocument>` and `ApplyConfiguration` to `PropelIQDbContext`
- [x] Run `dotnet ef migrations add AddClinicalDocument`
- [ ] Run `dotnet ef database update` *(blocked: `28P01` invalid DB credentials in current environment)*
- [ ] Verify two FK constraints on `ClinicalDocuments` via psql
- [x] Verify `ProcessingCompletedAt` is nullable and `FileSizeBytes` is bigint
