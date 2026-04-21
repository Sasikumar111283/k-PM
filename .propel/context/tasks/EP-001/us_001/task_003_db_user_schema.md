# Task - task_003_db_user_schema

## Requirement Reference

- **User Story**: US_001
- **Story Location**: .propel/context/tasks/EP-001/us_001/us_001.md
- **Acceptance Criteria**:
  - AC-1: `User` entity persists email (unique), passwordHash, role, isActive, createdAt, lastLoginAt to support login credential validation and role-based redirect.
- **Edge Cases**:
  - `isActive = false` on `User` → backend reads this flag to return 401 and block token issuance.
  - Malformed JWT attempt → `AuditLog` entity must exist to persist `InvalidTokenAttempt` events.

---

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

---

## Applicable Technology Stack

| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | N/A | — |
| Backend | ASP.NET Core | 9.0 |
| Database | PostgreSQL | 16 |
| ORM | EF Core | 9 |
| Schema Migration | EF Core Migrations | EF Core 9 |
| AI/ML | N/A | — |
| Vector Store | N/A | — |
| Mobile | N/A | — |

---

## AI References (AI Tasks Only)

| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

---

## Mobile References (Mobile Tasks Only)

| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

---

## Task Overview

Define and migrate the foundational PostgreSQL schema required by US_001. This task creates three entities: `ApplicationUser` (extending `IdentityUser` for ASP.NET Core Identity), `PatientProfile` (PHI-scoped sub-record linked 1:1 to ApplicationUser), and `AuditLog` (append-only security event log). EF Core 9 Migrations are used for all schema changes per DR-007. PHI-bearing columns on `PatientProfile` are marked for column-level encryption via ASP.NET Core Data Protection (DR-005). The `AuditLog` table grants no UPDATE or DELETE privileges to the application service account (DR-004). A seed migration populates the three initial role records.

---

## Dependent Tasks

- None — this is the foundational schema task; `task_002_be_auth_api.md` and `task_001_fe_login_ui.md` both depend on this task completing first.

---

## Impacted Components

| Component | Action | Notes |
|-----------|--------|-------|
| `Data/Entities/ApplicationUser.cs` | CREATE | Extends `IdentityUser`; adds `IsActive`, `Role`, `LastLoginAt`, `RefreshTokenHash`, `RefreshTokenExpiresAt` |
| `Data/Entities/PatientProfile.cs` | CREATE | PHI sub-record: `UserId` FK, `DateOfBirth`, `Gender`, `PreferredLanguage`, `InsuranceId`, `InsuranceName`, `EmergencyContact` |
| `Data/Entities/AuditLog.cs` | CREATE | Append-only event log; no FK on `UserId` (survives user deletion per DR-004) |
| `Data/AppDbContext.cs` | CREATE | EF Core `DbContext`; configures Identity, entity relationships, AuditLog append-only constraint |
| `Data/Migrations/` | CREATE | EF Core migration files generated from entity definitions |
| `Data/Seeds/RoleSeedMigration.cs` | CREATE | Idempotent seed for Patient, Staff, Admin role records |
| `Program.cs` | MODIFY | Register `AppDbContext` with PostgreSQL connection string from environment variable |

---

## Implementation Plan

1. **Define `ApplicationUser` entity** (`Data/Entities/ApplicationUser.cs`): extend `IdentityUser` (string PK), add `bool IsActive = true`, `string Role` (Patient | Staff | Admin), `DateTime? LastLoginAt`, `string? RefreshTokenHash`, `DateTime? RefreshTokenExpiresAt`. The `Role` column stores the single role claim used for RBAC; `RefreshTokenHash` stores a SHA-256 hash of the raw refresh token (never the raw value).

2. **Define `PatientProfile` entity** (`Data/Entities/PatientProfile.cs`): `Guid Id`, `string UserId` (FK → ApplicationUser), `string? DateOfBirth` (encrypted at rest via Data Protection), `string? Gender`, `string? PreferredLanguage`, `string? InsuranceId` (encrypted), `string? InsuranceName`, `string? EmergencyContact`. 1:1 relationship with `ApplicationUser`. Encrypt `DateOfBirth` and `InsuranceId` columns using ASP.NET Core `IDataProtector` at the service layer before persistence (DR-005).

3. **Define `AuditLog` entity** (`Data/Entities/AuditLog.cs`): `Guid Id` (default new Guid), `string? UserId` (no FK — survives user deletion), `string Action`, `string ResourceType`, `string? ResourceId`, `string? IpAddress`, `string? UserAgent`, `DateTime Timestamp = UtcNow`, `string? AdditionalContext` (JSONB). No navigation property to `ApplicationUser` (intentional — DR-004).

4. **Configure `AppDbContext`** (`Data/AppDbContext.cs`):
   - Extend `IdentityDbContext<ApplicationUser>`.
   - Add `DbSet<PatientProfile>` and `DbSet<AuditLog>`.
   - In `OnModelCreating`: configure `PatientProfile` unique index on `UserId`; configure `AuditLog` with no delete behaviour via DB-level trigger/comment annotation (document constraint — enforcement via service account privileges, not EF).
   - Set `AuditLog` to have no EF-level Update/Delete operations (readonly navigation pattern).

5. **Generate EF Core 9 migration** (`Data/Migrations/`): run `dotnet ef migrations add InitialAuthSchema --project Server/Server.csproj`. Review the generated `Up()` and `Down()` methods: confirm `Users` table includes all custom columns; confirm `PatientProfiles` table has FK and unique index on `UserId`; confirm `AuditLogs` table has no FK to `Users`.

6. **Add unique index on `ApplicationUser.Email`**: EF Core Identity already creates this; verify the migration includes the unique constraint.

7. **Add index on `ApplicationUser.RefreshTokenHash`**: partial index on non-null values for fast refresh token lookups.

8. **Seed migration** (`Data/Seeds/RoleSeedMigration.cs`): idempotent `INSERT INTO "AspNetRoles"` for `Patient`, `Staff`, `Admin` role names. Run as part of migration `Up()`; check existence before insert.

9. **Register `AppDbContext`** (`Program.cs`): `builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration["ConnectionStrings:DefaultConnection"]))` — connection string loaded from environment variable, never hardcoded.

---

## Current Project State

```
Server/
  Data/
    Entities/
      ApplicationUser.cs        ← IdentityUser + IsActive, Role, RefreshTokenHash (SHA-256), LastLoginAt ✓
      PatientProfile.cs         ← PHI sub-record; DateOfBirth + InsuranceId flagged for IDataProtector encryption ✓
      AuditLog.cs               ← Append-only; no FK to AspNetUsers (DR-004) ✓
    AppDbContext.cs              ← IdentityDbContext<ApplicationUser>; full EF config + indexes ✓
    AppDbContextFactory.cs      ← IDesignTimeDbContextFactory for dotnet-ef CLI ✓
    Migrations/
      20260421135643_InitialAuthSchema.cs         ← EF Core migration: all tables + indexes + role seed ✓
      20260421135643_InitialAuthSchema.Designer.cs
      AppDbContextModelSnapshot.cs
    Seeds/
      RoleSeedMigration.cs      ← Idempotent Patient/Staff/Admin role insert ✓
  Program.cs                    ← AddDbContext<AppDbContext> with Npgsql + retry; env-var connection string ✓
  Server.csproj                 ← Updated to net10.0; Npgsql 10.0.1; EF Design 10.0.0 ✓
```

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Server/Data/Entities/ApplicationUser.cs` | Extended Identity user with IsActive, Role, refresh token fields |
| CREATE | `Server/Data/Entities/PatientProfile.cs` | PHI sub-record with column-level encryption markers on sensitive fields |
| CREATE | `Server/Data/Entities/AuditLog.cs` | Append-only audit event entity; no FK to User |
| CREATE | `Server/Data/AppDbContext.cs` | EF Core DbContext extending IdentityDbContext |
| CREATE | `Server/Data/Migrations/<timestamp>_InitialAuthSchema.cs` | EF Core migration: Users, PatientProfiles, AuditLogs, Identity tables |
| CREATE | `Server/Data/Seeds/RoleSeedMigration.cs` | Idempotent seed for Patient/Staff/Admin roles |
| MODIFY | `Server/Program.cs` | Register AppDbContext with PostgreSQL connection string from env |

---

## External References

- [EF Core 9 — Getting Started with PostgreSQL (Npgsql)](https://www.npgsql.org/efcore/)
- [ASP.NET Core Identity — Custom User Data](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/add-user-data)
- [EF Core Migrations — Zero-Downtime Additive Changes](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)
- [ASP.NET Core Data Protection — Protecting Specific Fields](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/consumer-apis/overview)
- [OWASP — Cryptographic Failures (A02)](https://owasp.org/Top10/A02_2021-Cryptographic_Failures/)
- [design.md — DR-001, DR-004, DR-005, DR-007, NFR-003, NFR-005](.propel/context/docs/design.md)

---

## Build Commands

```bash
# Restore packages
dotnet restore

# Add EF Core migration (run after entities and DbContext are created)
dotnet ef migrations add InitialAuthSchema --project Server/Server.csproj

# Apply migration to database
dotnet ef database update --project Server/Server.csproj

# Verify migration SQL (review before applying to shared environments)
dotnet ef migrations script --project Server/Server.csproj

# Build
dotnet build
```

---

## Implementation Validation Strategy

- [ ] Unit tests pass (entity configuration, DbContext model validation)
- [ ] Migration `Up()` creates `Users`, `PatientProfiles`, `AuditLogs` tables with expected columns
- [ ] Migration `Down()` reverts cleanly without data loss
- [ ] Unique index on `ApplicationUser.NormalizedEmail` confirmed in migration
- [ ] Index on `ApplicationUser.RefreshTokenHash` confirmed in migration
- [ ] Unique index on `PatientProfile.UserId` confirmed
- [ ] `AuditLog` table has no FK constraint to `Users` table (DR-004)
- [ ] Role seed: Patient, Staff, Admin roles present after `dotnet ef database update`
- [ ] Connection string loaded from environment variable only — never from appsettings.json plaintext
- [ ] `PatientProfile.DateOfBirth` and `PatientProfile.InsuranceId` flagged for encryption in service layer

---

## Implementation Checklist

- [x] Create `ApplicationUser.cs` extending `IdentityUser` with `IsActive`, `Role`, `LastLoginAt`, `RefreshTokenHash`, `RefreshTokenExpiresAt`
- [x] Create `PatientProfile.cs` with `UserId` FK, PHI fields, document encryption intent for `DateOfBirth` and `InsuranceId`
- [x] Create `AuditLog.cs` with no FK to `ApplicationUser` (DR-004 compliance)
- [x] Create `AppDbContext.cs` extending `IdentityDbContext<ApplicationUser>`; configure entity relationships
- [x] Run `dotnet ef migrations add InitialAuthSchema` and verify generated SQL
- [x] Add partial index on `ApplicationUser.RefreshTokenHash` (non-null values only)
- [x] Create idempotent role seed in `RoleSeedMigration.cs`
- [x] Modify `Program.cs` to register `AppDbContext` with Npgsql using env-variable connection string
- [x] Verify `dotnet ef database update` applies migration without errors on local PostgreSQL 16
- [x] Verify `AuditLog` table has no FK to `Users` in generated migration SQL
