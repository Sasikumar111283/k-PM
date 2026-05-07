---
title: "Task 001 – PostgreSQL 16 + pgvector 0.7+ Setup + EF Core DbContext + Initial Migration"
task_id: "task_001"
story_id: "us_003"
epic: "EP-TECH"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_003 — PostgreSQL 16 + pgvector + Upstash Redis Configuration
- **Story Location:** .propel/context/tasks/EP-TECH/us_003/us_003.md
- **Acceptance Criteria:**
  - AC-1: When EF Core executes the initial migration, the PostgreSQL 16 database is created with the `vector` extension enabled and pgvector version ≥ 0.7.
  - AC-2: A test vector `INSERT` with 768 dimensions executes successfully and cosine similarity search returns results with no errors.
- **Edge Cases:**
  - pgvector is not installed on the PostgreSQL server → Migration fails with a descriptive error; README documents pgvector installation steps.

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

> Database and backend configuration only — no user-facing UI involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| ORM | Entity Framework Core + Npgsql EF Core Provider | EF Core 8.x |
| Database | PostgreSQL | 16 |
| Vector Extension | pgvector | 0.7+ |
| EF Core pgvector Support | EFCore.PgVector (via Npgsql) | 8.x |
| NuGet — Npgsql | Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> All NuGet packages MUST target .NET 8 / EF Core 8. The Npgsql EF Core provider version MUST match the EF Core major version (8.x). Do NOT use Npgsql 9.x — the locked database is PostgreSQL 16 and the locked EF Core version is 8.x per TR-003 and TR-014.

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
Configure PostgreSQL 16 as the primary data store and integrate it with the ASP.NET Core backend via EF Core 8 and the Npgsql provider. This task:

1. Adds and configures `Npgsql.EntityFrameworkCore.PostgreSQL` (EF Core 8 Npgsql provider with pgvector support)
2. Creates `PropelIQDbContext` as the application's single EF Core `DbContext` — the foundation for all domain entities added in subsequent data model stories (us_007–us_012)
3. Creates the initial EF Core migration that enables the `vector` PostgreSQL extension (`CREATE EXTENSION IF NOT EXISTS vector`)
4. Validates that pgvector 0.7+ is operational by running a 768-dimension vector `INSERT` + cosine similarity query
5. Documents PostgreSQL 16 + pgvector server setup in README

**768-dimension vectors** are used throughout the platform for Clinical BERT embeddings (AIR-003 semantic deduplication). The dimension is fixed here to ensure all future `vector` columns are schema-consistent.

This task is **foundational** — all data model stories (us_007–us_012) depend on `PropelIQDbContext` and the `vector` extension being present.

## Dependent Tasks
- **us_002/task_001** — Foundational — `PropelIQ.Api.csproj` and `Program.cs` must exist before EF Core can be registered in DI.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — EF Core DbContext (empty shell; entities added in us_007–us_012) |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/` | Backend — EF Core migrations directory |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/<timestamp>_InitialCreate.cs` | Backend — Initial migration enabling `vector` extension |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/<timestamp>_InitialCreate.Designer.cs` | Backend — EF Core migration snapshot |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/PropelIQDbContextModelSnapshot.cs` | Backend — EF Core model snapshot |
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Backend — Add Npgsql.EntityFrameworkCore.PostgreSQL NuGet reference |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Register `PropelIQDbContext` in DI with Npgsql provider |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — Add `ConnectionStrings:DefaultConnection` placeholder |
| MODIFY | `src/PropelIQ.Api/appsettings.Development.json` | Backend — Add local PostgreSQL connection string |
| MODIFY | `README.md` | Documentation — PostgreSQL 16 + pgvector installation steps |

## Implementation Plan

1. **Add NuGet packages**
   ```bash
   cd src/PropelIQ.Api
   dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 8.*
   dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.*
   ```
   `Npgsql.EntityFrameworkCore.PostgreSQL` 8.x includes built-in pgvector support via `UseVector()`. No separate pgvector NuGet package is needed.

2. **Create `PropelIQDbContext`**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs
   using Microsoft.EntityFrameworkCore;

   namespace PropelIQ.Api.Infrastructure.Data;

   public class PropelIQDbContext : DbContext
   {
       public PropelIQDbContext(DbContextOptions<PropelIQDbContext> options)
           : base(options) { }

       // DbSet<T> properties are added in data model stories (us_007–us_012)
       // Placeholder comment to signal this file will grow:
       // DbSet<User> Users => Set<User>();

       protected override void OnModelCreating(ModelBuilder modelBuilder)
       {
           base.OnModelCreating(modelBuilder);
           // Entity configurations registered here via IEntityTypeConfiguration<T>
           // in subsequent data model stories
       }
   }
   ```
   The DbContext is intentionally empty at this stage — domain entities are added story-by-story per TR-014 (schema-first, forward-compatible migrations).

3. **Register DbContext in `Program.cs`**
   ```csharp
   var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
       ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

   builder.Services.AddDbContext<PropelIQDbContext>(options =>
       options.UseNpgsql(connectionString, npgsqlOptions =>
           npgsqlOptions.UseVector()));   // enables pgvector type mapping
   ```
   `UseVector()` registers the `Vector` type with Npgsql so that `vector(768)` columns can be mapped to `float[]` or the `Pgvector.Vector` type in C# without manual type handlers.

4. **Add connection strings to `appsettings`**
   `appsettings.json` (placeholder — value supplied via environment variable or secrets in production):
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": ""
     }
   }
   ```
   `appsettings.Development.json` (local development):
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=propeliq_dev;Username=propeliq_user;Password=PLACEHOLDER"
     }
   }
   ```
   > **Security note:** The development password is a placeholder — developers must replace it with their local PostgreSQL credentials. The `appsettings.Development.json` file MUST be in `.gitignore` if it contains a real password. Prefer `dotnet user-secrets` for local development credentials.

5. **Create the initial EF Core migration enabling `vector` extension**
   ```bash
   cd src
   dotnet ef migrations add InitialCreate --project PropelIQ.Api --startup-project PropelIQ.Api
   ```
   After the migration file is generated, **manually edit** the `Up()` method to prepend the pgvector extension command:
   ```csharp
   protected override void Up(MigrationBuilder migrationBuilder)
   {
       // Enable pgvector extension — MUST run before any vector column creation
       migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;");

       // EF Core auto-generated table creation follows here (empty for initial migration)
   }

   protected override void Down(MigrationBuilder migrationBuilder)
   {
       // Do NOT drop the vector extension in Down() — other migrations may depend on it
       // migrationBuilder.Sql("DROP EXTENSION IF EXISTS vector;"); // intentionally omitted
   }
   ```
   The `CREATE EXTENSION IF NOT EXISTS vector` is idempotent — it is safe to run on a database where pgvector is already installed.

6. **Apply migration and validate pgvector operational**
   ```bash
   dotnet ef database update --project PropelIQ.Api --startup-project PropelIQ.Api
   ```
   After migration completes, run a manual validation query via `psql`:
   ```sql
   -- Confirm pgvector version >= 0.7
   SELECT extversion FROM pg_extension WHERE extname = 'vector';
   -- Expected: 0.7.x or higher

   -- Validate 768-dimension vector INSERT + cosine similarity search
   CREATE TEMP TABLE _pgvector_smoke_test (id serial, embedding vector(768));
   INSERT INTO _pgvector_smoke_test (embedding)
   VALUES ('[' || array_to_string(array_fill(0.1::float4, ARRAY[768]), ',') || ']');

   SELECT id, embedding <=> '[' || array_to_string(array_fill(0.1::float4, ARRAY[768]), ',') || ']' AS cosine_distance
   FROM _pgvector_smoke_test
   ORDER BY cosine_distance
   LIMIT 1;
   -- Expected: returns 1 row with cosine_distance ≈ 0.0 (identical vectors)

   DROP TABLE _pgvector_smoke_test;
   ```
   The `<=>` operator is pgvector's cosine distance operator. A result with no errors confirms AC-2.

7. **Document PostgreSQL 16 + pgvector setup in README**
   Add a `## Database Setup` section to `README.md`:
   - Install PostgreSQL 16: `winget install PostgreSQL.PostgreSQL`
   - Install pgvector: Clone `pgvector/pgvector`, run `make && make install` inside `psql`; or use pre-built binaries for Windows from the pgvector GitHub releases
   - Create database and user:
     ```sql
     CREATE USER propeliq_user WITH PASSWORD 'your_password';
     CREATE DATABASE propeliq_dev OWNER propeliq_user;
     GRANT ALL PRIVILEGES ON DATABASE propeliq_dev TO propeliq_user;
     ```
   - Apply migrations: `dotnet ef database update`

## Current Project State
```
PropelIQ_CK_AB/
├── app/                              ← us_001/task_001
├── src/                              ← us_002/task_001
│   ├── PropelIQ.sln
│   └── PropelIQ.Api/
│       ├── PropelIQ.Api.csproj       ← MODIFY: add Npgsql NuGet refs
│       ├── Program.cs                ← MODIFY: register DbContext
│       ├── appsettings.json          ← MODIFY: add ConnectionStrings section
│       ├── appsettings.Development.json  ← MODIFY: add local DB connection string
│       ├── Endpoints/HealthEndpoint.cs
│       ├── Infrastructure/
│       │   └── Logging/
│       └── Modules/
└── README.md
```

> `Infrastructure/Data/` does not exist yet — this task creates it.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Add `Npgsql.EntityFrameworkCore.PostgreSQL` 8.x and `Microsoft.EntityFrameworkCore.Design` 8.x |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | EF Core DbContext shell with `UseVector()` registered; empty DbSets (entities added in us_007–us_012) |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Register `PropelIQDbContext` in DI with `UseNpgsql(...).UseVector()` |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Add `ConnectionStrings.DefaultConnection` empty placeholder |
| MODIFY | `src/PropelIQ.Api/appsettings.Development.json` | Add local PostgreSQL connection string (password as placeholder) |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/<timestamp>_InitialCreate.cs` | Initial migration with `CREATE EXTENSION IF NOT EXISTS vector` |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/<timestamp>_InitialCreate.Designer.cs` | EF Core migration metadata |
| CREATE | `src/PropelIQ.Api/Infrastructure/Data/Migrations/PropelIQDbContextModelSnapshot.cs` | EF Core model snapshot |
| MODIFY | `README.md` | Add `## Database Setup` with PostgreSQL 16 + pgvector install steps, user/database creation, migration command |

## External References
- [Npgsql Entity Framework Core Provider — Getting started (.NET 8)](https://www.npgsql.org/efcore/index.html)
- [Npgsql pgvector support — UseVector() configuration](https://www.npgsql.org/efcore/mapping/vector.html)
- [pgvector GitHub — Installation from source](https://github.com/pgvector/pgvector#installation)
- [pgvector — Windows prebuilt binaries](https://github.com/pgvector/pgvector/releases)
- [EF Core 8 — Migrations overview](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/?tabs=dotnet-core-cli)
- [EF Core — Raw SQL migrations (MigrationBuilder.Sql)](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing?tabs=dotnet-core-cli#adding-raw-sql)
- [pgvector — Cosine similarity operator `<=>`](https://github.com/pgvector/pgvector#querying)
- [PostgreSQL 16 — CREATE EXTENSION](https://www.postgresql.org/docs/16/sql-createextension.html)

## Build Commands
```bash
# Add NuGet packages
cd src/PropelIQ.Api
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 8.*
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.*

# Create initial migration
cd src
dotnet ef migrations add InitialCreate \
  --project PropelIQ.Api \
  --startup-project PropelIQ.Api

# Apply migration to local PostgreSQL
dotnet ef database update \
  --project PropelIQ.Api \
  --startup-project PropelIQ.Api

# Verify pgvector version (run in psql)
# SELECT extversion FROM pg_extension WHERE extname = 'vector';
```

## Implementation Validation Strategy
- [x] `dotnet build` exits with code 0 after adding Npgsql NuGet packages
- [x] `dotnet ef migrations add InitialCreate` generates migration files without error
- [x] Generated `InitialCreate.cs` `Up()` method contains `migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;")`
- [ ] `dotnet ef database update` applies migration without error
- [ ] `SELECT extversion FROM pg_extension WHERE extname = 'vector'` returns `0.7` or higher
- [ ] 768-dimension vector `INSERT` + `<=>` cosine similarity query completes without error
- [x] `dotnet run` starts the backend with database registered; Serilog logs `Database connected` at INFO level (or equivalent startup confirmation)
- [x] `GET /api/v1/health` still returns HTTP 200 after DbContext registration
- [x] `appsettings.Development.json` contains `DefaultConnection` with `Host=localhost` (password is placeholder only — no real credential committed)
- [x] README `## Database Setup` section present with pgvector install steps

## Implementation Checklist
- [x] Run `dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 8.*` in `src/PropelIQ.Api/`
- [x] Run `dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.*`
- [x] Run `dotnet add package Pgvector --version 0.2.*` (required for `UseVector()` extension on `NpgsqlDataSourceBuilder` in Npgsql 8.0.x)
- [x] Create `Infrastructure/Data/PropelIQDbContext.cs` with empty DbContext + `DbContextOptions` constructor
- [x] Register `PropelIQDbContext` in `Program.cs` with `UseNpgsql(connectionString, o => o.UseVector())`
- [x] Add `ConnectionStrings.DefaultConnection` placeholder to `appsettings.json`
- [x] Add local PostgreSQL connection string (placeholder password) to `appsettings.Development.json`
- [x] Run `dotnet ef migrations add InitialCreate` to generate migration files
- [x] Edit generated migration `Up()` to prepend `migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;")`
- [ ] Run `dotnet ef database update` to apply migration to local PostgreSQL
- [ ] Run pgvector smoke-test SQL (version check + 768-dim INSERT + cosine similarity query)
- [x] Add `## Database Setup` section to README with PostgreSQL 16 + pgvector install steps
