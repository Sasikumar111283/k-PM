---
title: "Task 001 – User Entity + EF Core Configuration + Migration"
task_id: "task_001"
story_id: "us_007"
epic: "EP-DATA-I"
layer: "Backend / Database"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_007 — User + AppointmentSlot + Appointment Entity Scaffolding
- **Story Location:** .propel/context/tasks/EP-DATA-I/us_007/us_007.md
- **Acceptance Criteria:**
  - AC-1: EF Core migration for User applied → `Users` table contains: `UserId` (UUID PK), `Email` (unique), `PasswordHash`, `Role` (discriminator enum), `IsActive` (bool), `CreatedAt`, `LastLoginAt`, demographic PHI columns (name, phone, DOB) — with a unique index on `Email`.
- **Edge Cases:**
  - UUID PK collision → PostgreSQL `gen_random_uuid()` handles generation; collision probability negligible; EF Core propagates unique constraint violation if it ever occurs.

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
| Identity | Microsoft.AspNetCore.Identity.EntityFrameworkCore | 8.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> `AppUser` from us_004/task_001 already extends `IdentityUser` and is mapped via `IdentityDbContext<AppUser>`. This task does NOT create a second `User` entity — it **extends `AppUser`** with the domain-specific PHI fields (name, phone, DOB) and Role discriminator required by DR-001. The `Users` table in AC-1 maps to the `AspNetUsers` table created by ASP.NET Core Identity + the PHI columns added here.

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
Extend the `AppUser` entity (established in us_004/task_001) with the domain-specific fields required by DR-001: PHI demographic columns (FirstName, LastName, PhoneNumber, DateOfBirth), Role discriminator enum, IsActive flag, and LastLoginAt timestamp. Add EF Core configuration for these fields and generate a migration.

Key design decisions:
1. **`AppUser` extension, not a new entity** — ASP.NET Core Identity already owns the `AspNetUsers` table with `Id` (string UUID), `Email` (unique), `PasswordHash`. DR-001 maps to this table via additional columns. Creating a separate `User` entity would duplicate Identity's auth table and create FK complexity.
2. **`UserRole` enum (not `string`)** — The `Role` discriminator is an `int`-backed enum (`Patient = 0, Staff = 1, Admin = 2`) stored as a column on `AppUser`. ASP.NET Core Identity's `AspNetRoles` / `AspNetUserRoles` handles multi-role assignments; this column is a denormalized fast-read discriminator for single-role users (the common case).
3. **PHI field naming** — DR-001 specifies column-level encryption for PHI fields. This task adds the columns unencrypted; column-level encryption (ASP.NET Core Data Protection API) is added in a subsequent security hardening story. The columns are named to match the future encrypted form.
4. **`LastLoginAt` update** — Written by `AuthController.Login` (us_004/task_001 feature endpoint) on successful authentication.

## Dependent Tasks
- **us_004/task_001** — Foundational — `AppUser` entity and `IdentityDbContext<AppUser>` must exist.
- **us_005/task_002** — Foundational — `MigrationService` auto-apply must be configured.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Entities/AppUser.cs` | Backend — Add PHI fields (FirstName, LastName, PhoneNumber, DateOfBirth), UserRole enum, IsActive, LastLoginAt |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Enums/UserRole.cs` | Backend — UserRole enum: Patient = 0, Staff = 1, Admin = 2 |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Configuration/AppUserConfiguration.cs` | Backend — IEntityTypeConfiguration<AppUser>: unique index on Email, column constraints for PHI fields |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Apply `AppUserConfiguration` in `OnModelCreating` |
| CREATE | EF Core migration (auto-named) | Database — Adds PHI columns + UserRole + IsActive + LastLoginAt to AspNetUsers |

## Implementation Plan

1. **Create `UserRole` enum**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Enums/UserRole.cs
   namespace PropelIQ.Api.Modules.UserManagement.Enums;

   public enum UserRole
   {
       Patient = 0,
       Staff = 1,
       Admin = 2
   }
   ```

2. **Extend `AppUser` with domain fields**
   ```csharp
   // Modify: src/PropelIQ.Api/Modules/UserManagement/Entities/AppUser.cs
   using PropelIQ.Api.Modules.UserManagement.Enums;

   public class AppUser : IdentityUser
   {
       // Existing from us_004/task_001
       public string FirstName { get; set; } = string.Empty;
       public string LastName { get; set; } = string.Empty;
       public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

       // New in this task (DR-001)
       public string? PhoneNumber { get; set; }         // PHI — overrides IdentityUser.PhoneNumber (already exists)
       public DateOnly? DateOfBirth { get; set; }        // PHI
       public UserRole Role { get; set; } = UserRole.Patient;
       public bool IsActive { get; set; } = true;
       public DateTime? LastLoginAt { get; set; }
   }
   ```
   > `PhoneNumber` is already on `IdentityUser` — no duplicate column; this just documents it. `DateOfBirth` is new (PHI). `UserRole` is the denormalized fast discriminator.

3. **Create `AppUserConfiguration` (IEntityTypeConfiguration)**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Configuration/AppUserConfiguration.cs
   using Microsoft.EntityFrameworkCore;
   using Microsoft.EntityFrameworkCore.Metadata.Builders;

   namespace PropelIQ.Api.Modules.UserManagement.Configuration;

   public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
   {
       public void Configure(EntityTypeBuilder<AppUser> builder)
       {
           // Email unique index (already enforced by Identity; explicit for documentation)
           builder.HasIndex(u => u.Email)
               .IsUnique()
               .HasDatabaseName("IX_AspNetUsers_Email");

           // PHI columns — max lengths prevent unbounded text storage
           builder.Property(u => u.FirstName)
               .HasMaxLength(100)
               .IsRequired(false);

           builder.Property(u => u.LastName)
               .HasMaxLength(100)
               .IsRequired(false);

           builder.Property(u => u.DateOfBirth)
               .IsRequired(false);

           // Role stored as int (enum value) — fast discriminator read
           builder.Property(u => u.Role)
               .HasConversion<int>()
               .HasDefaultValue(UserRole.Patient);

           builder.Property(u => u.IsActive)
               .HasDefaultValue(true);

           builder.Property(u => u.LastLoginAt)
               .IsRequired(false);
       }
   }
   ```

4. **Register configuration in `PropelIQDbContext.OnModelCreating`**
   ```csharp
   protected override void OnModelCreating(ModelBuilder builder)
   {
       base.OnModelCreating(builder);
       builder.ApplyConfiguration(new AppUserConfiguration());
       // Slot and Appointment configurations added in task_002
   }
   ```

5. **Generate and apply migration**
   ```bash
   dotnet ef migrations add AddUserDomainFields --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migration adds columns: `DateOfBirth` (date, nullable), `Role` (int, default 0), `IsActive` (bool, default true), `LastLoginAt` (timestamptz, nullable) to `AspNetUsers`.
   `FirstName` and `LastName` already exist from us_004/task_001 migration — EF Core will skip those columns.

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs           ← MODIFY: ApplyConfiguration
│       └── Modules/
│           └── UserManagement/
│               ├── Entities/
│               │   └── AppUser.cs                ← MODIFY: add PHI fields + UserRole
│               ├── Enums/                         ← CREATE
│               └── Configuration/                 ← CREATE
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/UserManagement/Enums/UserRole.cs` | Enum: Patient=0, Staff=1, Admin=2 |
| MODIFY | `Modules/UserManagement/Entities/AppUser.cs` | Add DateOfBirth (PHI), Role (UserRole enum), IsActive, LastLoginAt |
| CREATE | `Modules/UserManagement/Configuration/AppUserConfiguration.cs` | IEntityTypeConfiguration: unique Email index, max lengths, enum as int, defaults |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | `builder.ApplyConfiguration(new AppUserConfiguration())` in `OnModelCreating` |
| CREATE | EF Core migration `AddUserDomainFields` | Adds DateOfBirth, Role, IsActive, LastLoginAt columns to AspNetUsers |

## External References
- [EF Core — IEntityTypeConfiguration pattern](https://learn.microsoft.com/en-us/ef/core/modeling/#grouping-configuration)
- [EF Core — Enum value conversions](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions?tabs=data-annotations#the-valueconverter-class)
- [ASP.NET Core Identity — Extending IdentityUser](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-8.0)
- [PostgreSQL — DateOnly mapping in Npgsql](https://www.npgsql.org/efcore/mapping/built-in-types.html)
- [DR-001 — User entity schema requirement](../../../docs/design.md)

## Build Commands
```bash
dotnet ef migrations add AddUserDomainFields --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api
dotnet build src/PropelIQ.Api
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [x] `dotnet ef migrations add AddUserDomainFields` generates migration with `DateOfBirth`, `Role`, `IsActive`, `LastLoginAt` columns
- [ ] `dotnet ef database update` applies without error
- [ ] `\d "AspNetUsers"` in psql shows all DR-001 columns: `UserId` (Id), `Email` (unique index), `PasswordHash`, `Role` (int), `IsActive` (bool), `CreatedAt`, `LastLoginAt`, `FirstName`, `LastName`, `DateOfBirth`
- [ ] `IX_AspNetUsers_Email` unique index is present
- [ ] `UserRole.Patient` is the default value for new users (int 0 in DB)

## Implementation Checklist
- [x] Create `Modules/UserManagement/Enums/UserRole.cs` (Patient=0, Staff=1, Admin=2)
- [x] Extend `AppUser.cs` with `DateOfBirth` (DateOnly?), `Role` (UserRole), `IsActive` (bool, default true), `LastLoginAt` (DateTime?)
- [x] Create `AppUserConfiguration.cs` implementing `IEntityTypeConfiguration<AppUser>`: unique Email index, HasMaxLength for FirstName/LastName, `HasConversion<int>()` for Role enum, defaults for IsActive and Role
- [x] Register `builder.ApplyConfiguration(new AppUserConfiguration())` in `PropelIQDbContext.OnModelCreating`
- [x] Run `dotnet ef migrations add AddUserDomainFields`
- [ ] Run `dotnet ef database update`
- [ ] Verify `AspNetUsers` table columns in psql match DR-001 schema
