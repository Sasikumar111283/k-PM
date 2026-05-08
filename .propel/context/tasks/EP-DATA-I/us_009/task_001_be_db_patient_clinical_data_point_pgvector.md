---
title: "Task 001 – PatientClinicalDataPoint Entity + pgvector Embedding Column + Self-Referencing FK + Migration"
task_id: "task_001"
story_id: "us_009"
epic: "EP-DATA-I"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_009 — PatientClinicalDataPoint + ClinicalConflict + MedicalCodeSuggestion Scaffolding
- **Story Location:** .propel/context/tasks/EP-DATA-I/us_009/us_009.md
- **Acceptance Criteria:**
  - AC-1: EF Core migration for PatientClinicalDataPoint is applied → `PatientClinicalDataPoints` table contains: `DataPointId` (UUID PK), `PatientId` (FK → AspNetUsers), `Category` (enum: Vital/Medication/Diagnosis/Allergy), `FieldName`, `FieldValue` (encrypted PHI placeholder), `SourceDocumentId` (FK → ClinicalDocuments), `ExtractedAt`, `IsDuplicate` (bool), `MergedIntoDataPointId` (nullable self-referencing FK), and an `Embedding` column of type `vector(768)`.
  - AC-4: A pgvector cosine similarity query using `<=>` on the `Embedding` column returns the top-K nearest neighbours — query returns correct results (performance NFR will be validated with real data volume in integration testing).
- **Edge Cases:**
  - Embedding vector dimension ≠ 768 → PostgreSQL raises a dimension mismatch error at write time. The application layer (NLP sidecar integration in EP-007) MUST validate vector dimension before DB write; this scaffold task establishes the `vector(768)` column type constraint.
  - `MergedIntoDataPointId` circular chain → Application service layer enforces max merge depth of 1 (merged record always points to canonical, never to another merged record). DB schema provides the self-referencing FK without cycle-detection constraints (DB cannot enumerate traversal paths efficiently).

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
| Vector Extension | pgvector 0.7+ via `Pgvector.EntityFrameworkCore` | 0.2+ |
| Database | PostgreSQL | 16 |
| Mobile | N/A | — |
| AI/ML | Clinical BERT (768-dim embeddings via NLP sidecar) | N/A |

> **pgvector mapping strategy:** The `Embedding` property is typed as `Vector` from the `Pgvector` NuGet package (`Pgvector.EntityFrameworkCore`). In EF Core configuration, `.HasColumnType("vector(768)")` specifies the column type. The `UseVector()` extension on `NpgsqlDbContextOptionsBuilder` (already configured in us_003/task_001's `PropelIQDbContext`) ensures the pgvector extension is enabled. The `vector(768)` type enforces exactly 768 dimensions at the PostgreSQL level — any insert with a different dimension raises `ERROR: expected 768 dimensions, not N` (AC-4 edge case, DR-006, AIR-003).

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Yes — embedding column is the storage target for Clinical BERT 768-dim vectors |
| **AIR Requirements** | AIR-003 (semantic similarity dedup via pgvector cosine similarity) |
| **AI Pattern** | pgvector cosine similarity `<=>` operator for nearest-neighbour search |
| **Prompt Template Path** | N/A (scaffold task; NLP integration is EP-007) |
| **Guardrails Config** | N/A |
| **Model Provider** | Clinical BERT (768-dim) via FastAPI NLP sidecar |

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Create the `PatientClinicalDataPoint` entity as the core AI data structure for the 360° Patient View (DR-006, AIR-003). This entity holds atomic extracted clinical facts with a `vector(768)` embedding column enabling pgvector cosine similarity search for near-duplicate detection. It also carries a self-referencing nullable FK (`MergedIntoDataPointId`) for de-duplication chain tracking.

Key design decisions:
1. **`Embedding` typed as `Vector`** — Requires `Pgvector.EntityFrameworkCore` NuGet package. The C# type `Vector` (from `Pgvector` namespace) maps natively to the PostgreSQL `vector(N)` type when using the Npgsql pgvector plugin. Configuration uses `.HasColumnType("vector(768)")`. The `UseVector()` call on `NpgsqlDbContextOptionsBuilder` (from us_003/task_001) registers the vector type mapping globally — no per-entity setup needed beyond `HasColumnType`.
2. **Self-referencing FK (`MergedIntoDataPointId`)** — `MergedIntoDataPointId` (nullable `Guid?`) references `DataPointId` in the same table. EF Core configuration uses `.HasOne(d => d.MergedInto).WithMany().HasForeignKey(d => d.MergedIntoDataPointId).IsRequired(false).OnDelete(DeleteBehavior.NoAction)`. `NoAction` is required for self-referencing FKs in PostgreSQL to avoid cycle detection errors during cascades; no cascade delete semantics are needed here.
3. **`FieldValue` as encrypted PHI placeholder** — DR-006 specifies `FieldValue` as an encrypted field. In this scaffold task, `FieldValue` is a plain `text` column with a `HasComment` marking it as PHI requiring AES-256 encryption at the application layer before write. Actual column-level encryption is implemented in the document processor service (EP-007).
4. **`DataCategory` enum as int** — `Vital = 0, Medication = 1, Diagnosis = 2, Allergy = 3`. Int-backed, consistent with existing enum pattern. Stored as `integer` in PostgreSQL.
5. **HNSW index for pgvector** — For production cosine similarity performance (AC-4), an HNSW index on the `Embedding` column is added in the migration using raw SQL: `CREATE INDEX CONCURRENTLY IF NOT EXISTS IX_PatientClinicalDataPoints_Embedding_Cosine ON "PatientClinicalDataPoints" USING hnsw ("Embedding" vector_cosine_ops)`. This index supports the `<=>` operator used by the NLP dedup pipeline (AIR-003).
6. **`PatientId` FK → `AspNetUsers.Id`** — `string` type (ASP.NET Core Identity PK). `DeleteBehavior.Restrict` — patient cannot be deleted while clinical data points exist.
7. **`SourceDocumentId` FK → `ClinicalDocuments`** — `DeleteBehavior.Restrict` — source document cannot be deleted while derived data points exist (maintains source traceability per DR-006).

## Dependent Tasks
- **us_003/task_001** — `UseVector()` on `NpgsqlDbContextOptionsBuilder` and `CREATE EXTENSION IF NOT EXISTS vector` migration already applied.
- **us_007/task_001** — `AspNetUsers` table exists (PatientId FK target).
- **us_008/task_002** — `ClinicalDocuments` table exists (SourceDocumentId FK target).
- **us_005/task_002** — `MigrationService` auto-apply configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/DataCategory.cs` | Backend — DataCategory enum: Vital=0, Medication=1, Diagnosis=2, Allergy=3 |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/PatientClinicalDataPoint.cs` | Backend — PatientClinicalDataPoint entity with Vector(768) Embedding + self-ref FK |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/PatientClinicalDataPointConfiguration.cs` | Backend — IEntityTypeConfiguration: vector(768) column, self-ref FK NoAction, PHI comment |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add DbSet<PatientClinicalDataPoint>; register configuration |
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Backend — Add `Pgvector.EntityFrameworkCore` NuGet package (if not already present from us_003) |
| CREATE | EF Core migration `AddPatientClinicalDataPoint` | Database — PatientClinicalDataPoints table + HNSW index |

## Implementation Plan

1. **Verify / add `Pgvector.EntityFrameworkCore` NuGet package**
   ```bash
   dotnet add src/PropelIQ.Api package Pgvector.EntityFrameworkCore
   ```
   This provides the `Vector` C# type and the `.HasPostgresExtension("vector")` / `UseVector()` integration. The `UseVector()` call was already added to `PropelIQDbContext` in us_003/task_001 — no change needed there.

2. **Create `DataCategory` enum**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Enums/DataCategory.cs
   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

   public enum DataCategory
   {
       Vital = 0,
       Medication = 1,
       Diagnosis = 2,
       Allergy = 3
   }
   ```

3. **Create `PatientClinicalDataPoint` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Entities/PatientClinicalDataPoint.cs
   using Pgvector;
   using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   public class PatientClinicalDataPoint
   {
       public Guid DataPointId { get; set; } = Guid.NewGuid();
       public string PatientId { get; set; } = string.Empty;       // FK → AspNetUsers.Id
       public Guid SourceDocumentId { get; set; }                   // FK → ClinicalDocuments
       public DataCategory Category { get; set; }
       public string FieldName { get; set; } = string.Empty;
       // PHI: application layer MUST encrypt with AES-256 before write
       public string FieldValue { get; set; } = string.Empty;
       public bool IsDuplicate { get; set; } = false;
       public Guid? MergedIntoDataPointId { get; set; }             // nullable self-ref FK
       public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
       // 768-dim Clinical BERT embedding for pgvector cosine similarity (AIR-003)
       public Vector? Embedding { get; set; }

       // Navigation
       public AppUser Patient { get; set; } = null!;
       public ClinicalDocument SourceDocument { get; set; } = null!;
       public PatientClinicalDataPoint? MergedInto { get; set; }    // self-ref navigation
   }
   ```

4. **Create `PatientClinicalDataPointConfiguration`**
   ```csharp
   // src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/PatientClinicalDataPointConfiguration.cs
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;
   using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

   namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

   public class PatientClinicalDataPointConfiguration : IEntityTypeConfiguration<PatientClinicalDataPoint>
   {
       public void Configure(EntityTypeBuilder<PatientClinicalDataPoint> builder)
       {
           builder.HasKey(d => d.DataPointId);

           builder.Property(d => d.DataPointId)
               .HasDefaultValueSql("gen_random_uuid()");

           builder.Property(d => d.Category)
               .HasConversion<int>();

           // PHI column: AES-256 encrypted by application layer before write
           builder.Property(d => d.FieldValue)
               .HasColumnType("text")
               .HasComment("PHI: AES-256 encrypted by application layer before write.")
               .IsRequired();

           builder.Property(d => d.FieldName)
               .HasMaxLength(256)
               .IsRequired();

           // 768-dim pgvector embedding (Clinical BERT, AIR-003)
           builder.Property(d => d.Embedding)
               .HasColumnType("vector(768)")
               .IsRequired(false);

           // FK: PatientId → AspNetUsers
           builder.HasOne(d => d.Patient)
               .WithMany()
               .HasForeignKey(d => d.PatientId)
               .OnDelete(DeleteBehavior.Restrict);

           // FK: SourceDocumentId → ClinicalDocuments
           builder.HasOne(d => d.SourceDocument)
               .WithMany()
               .HasForeignKey(d => d.SourceDocumentId)
               .OnDelete(DeleteBehavior.Restrict);

           // Self-referencing FK: MergedIntoDataPointId → DataPointId (nullable)
           // NoAction prevents cascade cycle errors in PostgreSQL
           builder.HasOne(d => d.MergedInto)
               .WithMany()
               .HasForeignKey(d => d.MergedIntoDataPointId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.NoAction);
       }
   }
   ```

5. **Register DbSet and configuration in `PropelIQDbContext`**
   ```csharp
   public DbSet<PatientClinicalDataPoint> PatientClinicalDataPoints => Set<PatientClinicalDataPoint>();

   // In OnModelCreating:
   builder.ApplyConfiguration(new PatientClinicalDataPointConfiguration());
   ```

6. **Generate migration and add HNSW index**
   ```bash
   dotnet ef migrations add AddPatientClinicalDataPoint --project src/PropelIQ.Api
   ```
   After generation, **manually add** the HNSW index to the migration's `Up()` method:
   ```csharp
   // In the generated migration Up() method, append:
   migrationBuilder.Sql(
       "CREATE INDEX CONCURRENTLY IF NOT EXISTS \"IX_PatientClinicalDataPoints_Embedding_Cosine\" " +
       "ON \"PatientClinicalDataPoints\" USING hnsw (\"Embedding\" vector_cosine_ops);");

   // In Down() method:
   migrationBuilder.Sql(
       "DROP INDEX IF EXISTS \"IX_PatientClinicalDataPoints_Embedding_Cosine\";");
   ```
   > Note: `CREATE INDEX CONCURRENTLY` cannot run inside a transaction. EF Core migrations run in a transaction by default. Override this by adding `migrationBuilder.Sql("...", suppressTransaction: true)` or by marking the migration class with `[DbContext]` and overriding `BuildTargetModel`. The simplest approach is to use `suppressTransaction: true` on the HNSW index SQL statement.

   ```csharp
   migrationBuilder.Sql(
       "CREATE INDEX IF NOT EXISTS \"IX_PatientClinicalDataPoints_Embedding_Cosine\" " +
       "ON \"PatientClinicalDataPoints\" USING hnsw (\"Embedding\" vector_cosine_ops);",
       suppressTransaction: true);
   ```

7. **Apply migration**
   ```bash
   dotnet ef database update --project src/PropelIQ.Api
   ```

8. **Validate pgvector column and HNSW index (AC-4)**
   ```sql
   -- Verify column type
   SELECT column_name, data_type, udt_name FROM information_schema.columns
   WHERE table_name = 'PatientClinicalDataPoints' AND column_name = 'Embedding';
   -- Expected: udt_name = 'vector'

   -- Verify HNSW index
   SELECT indexname, indexdef FROM pg_indexes
   WHERE tablename = 'PatientClinicalDataPoints';
   -- Expected: IX_PatientClinicalDataPoints_Embedding_Cosine with USING hnsw

   -- Dimension mismatch test (edge case validation)
   INSERT INTO "PatientClinicalDataPoints" (..., "Embedding") VALUES (..., '[1,2,3]'::vector);
   -- Expected: ERROR: expected 768 dimensions, not 3

   -- Cosine similarity query (AC-4)
   SELECT "DataPointId", "Embedding" <=> '[0.1, ...]'::vector AS distance
   FROM "PatientClinicalDataPoints"
   ORDER BY distance
   LIMIT 5;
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
│           └── ClinicalIntelligence/
│               ├── Entities/
│               │   ├── IntakeRecord.cs           ← from us_008/task_001
│               │   └── ClinicalDocument.cs       ← from us_008/task_002
│               ├── Enums/
│               │   ├── IntakeSource.cs           ← from us_008/task_001
│               │   └── DocumentProcessingStatus.cs ← from us_008/task_002
│               └── Configuration/
│                   ├── IntakeRecordConfiguration.cs
│                   └── ClinicalDocumentConfiguration.cs
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/ClinicalIntelligence/Enums/DataCategory.cs` | Vital=0, Medication=1, Diagnosis=2, Allergy=3 |
| CREATE | `Modules/ClinicalIntelligence/Entities/PatientClinicalDataPoint.cs` | All DR-006 fields; Vector? Embedding; self-ref nullable FK MergedIntoDataPointId |
| CREATE | `Modules/ClinicalIntelligence/Configuration/PatientClinicalDataPointConfiguration.cs` | vector(768) column type; self-ref NoAction FK; Restrict on PatientId + SourceDocumentId; PHI HasComment on FieldValue |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add `DbSet<PatientClinicalDataPoint>`, `ApplyConfiguration(new PatientClinicalDataPointConfiguration())` |
| MODIFY | `PropelIQ.Api.csproj` | Add `Pgvector.EntityFrameworkCore` package (if not already present) |
| CREATE | EF Core migration `AddPatientClinicalDataPoint` | PatientClinicalDataPoints table + HNSW index (suppressTransaction: true) |

## External References
- [Pgvector.EntityFrameworkCore — EF Core integration](https://github.com/pgvector/pgvector-dotnet#entity-framework-core)
- [pgvector — HNSW index type](https://github.com/pgvector/pgvector#hnsw)
- [pgvector — Cosine distance operator `<=>`](https://github.com/pgvector/pgvector#querying)
- [EF Core — Self-referencing relationships](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/self-referencing)
- [EF Core — suppressTransaction in migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/operations#using-migrationbuildersql)
- [DR-006 — PatientClinicalDataPoint schema](../../../docs/design.md)
- [AIR-003 — Semantic dedup via pgvector](../../../docs/design.md)

## Build Commands
```bash
dotnet add src/PropelIQ.Api package Pgvector.EntityFrameworkCore
dotnet ef migrations add AddPatientClinicalDataPoint --project src/PropelIQ.Api
# Manually add HNSW index SQL with suppressTransaction: true to migration Up()/Down()
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [x] Migration generates `PatientClinicalDataPoints` table without error
- [ ] `\d "PatientClinicalDataPoints"` shows `Embedding` column as type `vector(768)`
- [x] HNSW index `IX_PatientClinicalDataPoints_Embedding_Cosine` exists with `vector_cosine_ops`
- [ ] Insert with wrong dimension (e.g., 3-dim vector) raises PostgreSQL dimension mismatch error
- [ ] Cosine similarity `<=>` query executes and returns ranked results
- [x] Self-referencing FK constraint exists for `MergedIntoDataPointId` with `NO ACTION` on delete
- [x] FK RESTRICT on `PatientId` (AspNetUsers) and `SourceDocumentId` (ClinicalDocuments)

## Implementation Checklist
- [x] Add `Pgvector.EntityFrameworkCore` NuGet package to `PropelIQ.Api.csproj`
- [x] Create `DataCategory.cs` enum (Vital=0, Medication=1, Diagnosis=2, Allergy=3)
- [x] Create `PatientClinicalDataPoint.cs` with all DR-006 fields: DataPointId, PatientId (string FK), SourceDocumentId (Guid FK), Category, FieldName, FieldValue (PHI), IsDuplicate, MergedIntoDataPointId (Guid? self-ref), ExtractedAt, Embedding (Vector?)
- [x] Create `PatientClinicalDataPointConfiguration.cs`: `HasColumnType("vector(768)")` on Embedding; self-ref `HasOne→WithMany` with `DeleteBehavior.NoAction`; `HasComment` on FieldValue; Restrict on PatientId + SourceDocumentId
- [x] Add `DbSet<PatientClinicalDataPoint>` and `ApplyConfiguration` to `PropelIQDbContext`
- [x] Run `dotnet ef migrations add AddPatientClinicalDataPoint`
- [x] Manually add HNSW index SQL (`suppressTransaction: true`) to migration `Up()` and `Down()`
- [ ] Run `dotnet ef database update` and verify vector column + HNSW index in psql *(blocked: `28P01` invalid DB credentials in current environment)*
