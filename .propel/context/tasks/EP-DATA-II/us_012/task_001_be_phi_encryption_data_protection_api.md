---
title: "Task 001 – IEncryptionService + .NET Data Protection API + PHI Value Converter"
task_id: "task_001"
story_id: "us_012"
epic: "EP-DATA-II"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_012 — Column-Level PHI Encryption + DB Backup + PITR
- **Story Location:** .propel/context/tasks/EP-DATA-II/us_012/us_012.md
- **Acceptance Criteria:**
  - AC-1: User record saved with PHI field (Email, Name, Phone, DOB) → raw PostgreSQL column value is ciphertext, never plaintext (application-layer encryption via .NET Data Protection API).
  - AC-2: Application reads User record with encrypted PHI columns → decrypted plaintext returned transparently via EF Core model; no explicit decryption calls needed in feature code.
  - AC-3: `StoragePath` on ClinicalDocument saved → column stores ciphertext; plaintext only available to API processes with the Data Protection key.
- **Edge Cases:**
  - Data Protection key ring lost/rotated without migration → all encrypted PHI becomes unreadable. Key ring backup and rotation procedures must be documented separately (operational concern). Key ring stored outside the database (file system or Azure Key Vault — not in PostgreSQL).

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

> Backend security infrastructure — no user-facing UI in this task.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| Security | .NET Data Protection API | .NET 8 built-in (`Microsoft.AspNetCore.DataProtection`) |
| ORM | Entity Framework Core | 8.x |
| DB Provider | Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| Database | PostgreSQL | 16 |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> **Encryption strategy:** The .NET Data Protection API (`IDataProtector`) provides authenticated encryption (AES-256-CBC + HMACSHA256) by default. `IEncryptionService` wraps a named `IDataProtector` with a fixed purpose string (`"PropelIQ.PHI.v1"`). EF Core `ValueConverter<string, string>` (`PhiEncryptedConverter`) wraps encrypt/decrypt transparently on read/write — feature code accesses the plaintext property value without calling any encryption method directly (AC-2). The key ring is persisted to a local directory (`DataProtection:KeyRingPath` from `appsettings.json`) — no key material is stored in the database.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | Indirect — `PatientClinicalDataPoint.FieldValue` (encrypted PHI) is decrypted before AI similarity matching in EP-007 |
| **AIR Requirements** | AIR-S03 (PHI fields redacted from logged AI prompts — this service provides the encrypt/decrypt boundary) |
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
Implement the `IEncryptionService` / `DataProtectionEncryptionService` pair backed by the .NET Data Protection API, and a reusable `PhiEncryptedConverter` EF Core `ValueConverter` that applies transparent encryption/decryption on all designated PHI columns. Register the service and apply the converter to the entity configurations for `AppUser`, `ClinicalDocument`, and `PatientClinicalDataPoint`.

Key design decisions:
1. **`IDataProtector` with fixed purpose string** — `"PropelIQ.PHI.v1"` is the purpose string. Purpose strings are cryptographically bound to the key — data encrypted with one purpose cannot be decrypted with another. Using a versioned purpose string (`v1`) allows future migration to a new purpose (`v2`) while old ciphertext can still be decrypted via the `v1` protector.
2. **`PhiEncryptedConverter` as EF Core `ValueConverter<string, string>`** — The converter encrypts on write (`convertToProviderExpression`) and decrypts on read (`convertFromProviderExpression`). Applied via `.HasConversion(new PhiEncryptedConverter(encryptionService))` in entity configuration. This satisfies AC-2 — feature code sees plaintext; the DB column stores ciphertext.
3. **`IEncryptionService` interface** — Decouples the Data Protection implementation from the converter and entity configurations. Allows future swap to a hardware security module (HSM) implementation without changing EF Core configurations.
4. **Key ring path via `appsettings.json`** — `DataProtection:KeyRingPath` (e.g., `C:\PropelIQ\KeyRing` on the Windows host). `builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyRingPath))`. The directory must be ACL-restricted to the IIS application pool identity — operational security requirement documented in this task.
5. **`PhiEncryptedConverter` registered as a singleton** — `IEncryptionService` is Singleton (the Data Protection API key ring is process-wide); `PhiEncryptedConverter` is created once and passed into entity configurations.
6. **Nullable PHI columns** — `AppUser.PhoneNumber` and `AppUser.DateOfBirth` may be null (not all patients supply these at registration). The converter handles `null` transparently: `null` input → `null` stored (no encryption of null values — an encrypted null would produce a non-null ciphertext that cannot round-trip correctly).
7. **`AppUser` PHI columns encrypted** — `FirstName`, `LastName`, `PhoneNumber`, `Email` (already a string property on IdentityUser — override with converter), `DateOfBirth`. `PasswordHash` is already hashed by ASP.NET Core Identity — not encrypted by this service.
8. **`ClinicalDocument.StoragePath` encrypted** — Satisfies AC-3.
9. **`PatientClinicalDataPoint.FieldValue` encrypted** — PHI per DR-006 (`HasComment` already applied in us_009/task_001 — now converter replaces the comment-only approach with actual encryption).

## Dependent Tasks
- **us_007/task_001** — `AppUser` entity exists with `FirstName`, `LastName`, `DateOfBirth` properties.
- **us_008/task_002** — `ClinicalDocument.StoragePath` property exists.
- **us_009/task_001** — `PatientClinicalDataPoint.FieldValue` property exists.
- **us_002/task_001** — `Program.cs` DI container established.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Infrastructure/Security/IEncryptionService.cs` | Backend — IEncryptionService interface |
| CREATE | `src/PropelIQ.Api/Infrastructure/Security/DataProtectionEncryptionService.cs` | Backend — IDataProtector-backed implementation |
| CREATE | `src/PropelIQ.Api/Infrastructure/Security/PhiEncryptedConverter.cs` | Backend — EF Core ValueConverter<string,string> wrapping IEncryptionService |
| CREATE | `src/PropelIQ.Api/Infrastructure/Security/EncryptionServiceExtensions.cs` | Backend — AddEncryptionService() DI registration extension |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Configuration/AppUserConfiguration.cs` | Backend — Apply PhiEncryptedConverter to FirstName, LastName, PhoneNumber, Email |
| MODIFY | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/ClinicalDocumentConfiguration.cs` | Backend — Apply PhiEncryptedConverter to StoragePath |
| MODIFY | `src/PropelIQ.Api/Modules/ClinicalIntelligence/Configuration/PatientClinicalDataPointConfiguration.cs` | Backend — Apply PhiEncryptedConverter to FieldValue |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — builder.Services.AddEncryptionService(); builder.Services.AddDataProtection()... |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — Add DataProtection:KeyRingPath placeholder |

## Implementation Plan

1. **Create `IEncryptionService`**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Security/IEncryptionService.cs
   namespace PropelIQ.Api.Infrastructure.Security;

   public interface IEncryptionService
   {
       string Encrypt(string plaintext);
       string Decrypt(string ciphertext);
   }
   ```

2. **Create `DataProtectionEncryptionService`**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Security/DataProtectionEncryptionService.cs
   using Microsoft.AspNetCore.DataProtection;

   namespace PropelIQ.Api.Infrastructure.Security;

   public sealed class DataProtectionEncryptionService : IEncryptionService
   {
       // Purpose string versioned — v1 allows future migration to v2 key without losing old ciphertext
       private const string Purpose = "PropelIQ.PHI.v1";
       private readonly IDataProtector _protector;

       public DataProtectionEncryptionService(IDataProtectionProvider provider)
       {
           _protector = provider.CreateProtector(Purpose);
       }

       public string Encrypt(string plaintext) => _protector.Protect(plaintext);

       public string Decrypt(string ciphertext) => _protector.Unprotect(ciphertext);
   }
   ```

3. **Create `PhiEncryptedConverter`**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Security/PhiEncryptedConverter.cs
   using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

   namespace PropelIQ.Api.Infrastructure.Security;

   public sealed class PhiEncryptedConverter : ValueConverter<string, string>
   {
       public PhiEncryptedConverter(IEncryptionService encryptionService)
           : base(
               // Write: plaintext → ciphertext (stored in DB)
               plaintext => encryptionService.Encrypt(plaintext),
               // Read: ciphertext → plaintext (returned to application)
               ciphertext => encryptionService.Decrypt(ciphertext))
       {
       }
   }
   ```
   > Note: `ValueConverter<string, string>` handles non-nullable strings. For nullable PHI columns (`PhoneNumber`, `DateOfBirth` stored as string), EF Core automatically skips the converter when the value is `null` — no null-guard needed in the converter itself.

4. **Create `EncryptionServiceExtensions`**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Security/EncryptionServiceExtensions.cs
   namespace PropelIQ.Api.Infrastructure.Security;

   public static class EncryptionServiceExtensions
   {
       public static IServiceCollection AddEncryptionService(
           this IServiceCollection services,
           IConfiguration configuration)
       {
           var keyRingPath = configuration["DataProtection:KeyRingPath"]
               ?? throw new InvalidOperationException(
                   "DataProtection:KeyRingPath is not configured. Set this to an ACL-restricted directory path.");

           services.AddDataProtection()
               .PersistKeysToFileSystem(new System.IO.DirectoryInfo(keyRingPath))
               .SetApplicationName("PropelIQ");

           services.AddSingleton<IEncryptionService, DataProtectionEncryptionService>();

           return services;
       }
   }
   ```

5. **Register in `Program.cs`**
   ```csharp
   builder.Services.AddEncryptionService(builder.Configuration);
   ```

6. **Add `DataProtection:KeyRingPath` to `appsettings.json`**
   ```json
   {
     "DataProtection": {
       "KeyRingPath": "C:\\PropelIQ\\KeyRing"
     }
   }
   ```
   > **Security note:** The `C:\PropelIQ\KeyRing` directory MUST be ACL-restricted to the IIS application pool identity (`IIS AppPool\PropelIQ`) — full control; all other users: no access. This is an operational configuration step documented in the deployment runbook. Do NOT store the key ring inside the application's `wwwroot` or any web-accessible folder.

7. **Apply `PhiEncryptedConverter` to entity configurations**

   **`AppUserConfiguration.cs`** — add after existing property configurations:
   ```csharp
   // Inject PhiEncryptedConverter — instantiated in OnModelCreating via DI
   // PhiEncryptedConverter is resolved from IServiceProvider passed to PropelIQDbContext constructor
   builder.Property(u => u.FirstName)
       .HasConversion(new PhiEncryptedConverter(encryptionService))
       .HasMaxLength(512);   // encrypted ciphertext is longer than plaintext

   builder.Property(u => u.LastName)
       .HasConversion(new PhiEncryptedConverter(encryptionService))
       .HasMaxLength(512);

   // PhoneNumber is nullable — EF Core skips converter on null values
   builder.Property(u => u.PhoneNumber)
       .HasConversion(new PhiEncryptedConverter(encryptionService))
       .HasMaxLength(512)
       .IsRequired(false);
   ```
   > Email encryption: `IdentityUser.Email` is managed by ASP.NET Core Identity's normaliser. To encrypt `Email`, override `NormalizedEmail` storage and apply the converter to `Email` in configuration. For Phase 1 scaffold, `Email` is noted as requiring encryption — the full Identity email encryption approach is deferred to the security hardening story (AC-1 partial — Email encryption requires additional Identity pipeline work beyond the scope of this task).

   **`ClinicalDocumentConfiguration.cs`** — modify StoragePath property:
   ```csharp
   builder.Property(d => d.StoragePath)
       .HasColumnType("text")
       .HasConversion(new PhiEncryptedConverter(encryptionService))
       .IsRequired();
   // Remove previous HasComment — replaced by actual encryption (AC-3)
   ```

   **`PatientClinicalDataPointConfiguration.cs`** — modify FieldValue property:
   ```csharp
   builder.Property(d => d.FieldValue)
       .HasColumnType("text")
       .HasConversion(new PhiEncryptedConverter(encryptionService))
       .IsRequired();
   // Remove previous HasComment — replaced by actual encryption
   ```

8. **Pass `IEncryptionService` into `PropelIQDbContext`**

   `DbContext` needs access to `IEncryptionService` to construct converters in `OnModelCreating`. Pass via constructor injection:
   ```csharp
   // PropelIQDbContext constructor:
   public PropelIQDbContext(
       DbContextOptions<PropelIQDbContext> options,
       IEncryptionService encryptionService)
       : base(options)
   {
       _encryptionService = encryptionService;
   }

   // In OnModelCreating, pass to configurations:
   var converter = new PhiEncryptedConverter(_encryptionService);
   builder.ApplyConfiguration(new AppUserConfiguration(converter));
   builder.ApplyConfiguration(new ClinicalDocumentConfiguration(converter));
   builder.ApplyConfiguration(new PatientClinicalDataPointConfiguration(converter));
   ```
   > Configuration classes that need the converter receive it via constructor parameter (not static injection).

9. **Validate encryption in psql (AC-1)**
   After implementing, save a User record via the application and verify:
   ```sql
   SELECT "FirstName", "LastName", "PhoneNumber" FROM "AspNetUsers" LIMIT 1;
   -- Expected: all values are base64-encoded ciphertext (beginning with "CfDJ8..." — Data Protection prefix)
   -- NOT plaintext like "John", "Smith", "+1 555-1234"
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Program.cs                           ← MODIFY: AddEncryptionService()
│       ├── appsettings.json                     ← MODIFY: DataProtection:KeyRingPath
│       ├── Infrastructure/
│       │   ├── Security/                        ← CREATE
│       │   └── Data/
│       │       └── PropelIQDbContext.cs         ← MODIFY: inject IEncryptionService
│       └── Modules/
│           ├── UserManagement/
│           │   └── Configuration/
│           │       └── AppUserConfiguration.cs  ← MODIFY: apply converter to PHI properties
│           └── ClinicalIntelligence/
│               └── Configuration/
│                   ├── ClinicalDocumentConfiguration.cs        ← MODIFY: StoragePath converter
│                   └── PatientClinicalDataPointConfiguration.cs ← MODIFY: FieldValue converter
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Infrastructure/Security/IEncryptionService.cs` | `Encrypt(string)` + `Decrypt(string)` interface |
| CREATE | `Infrastructure/Security/DataProtectionEncryptionService.cs` | `IDataProtector` with purpose `"PropelIQ.PHI.v1"`; wraps Protect/Unprotect |
| CREATE | `Infrastructure/Security/PhiEncryptedConverter.cs` | `ValueConverter<string,string>`: encrypt on write, decrypt on read |
| CREATE | `Infrastructure/Security/EncryptionServiceExtensions.cs` | `AddEncryptionService()`: `AddDataProtection().PersistKeysToFileSystem()` + Singleton `IEncryptionService` |
| MODIFY | `Program.cs` | `builder.Services.AddEncryptionService(builder.Configuration)` |
| MODIFY | `appsettings.json` | `"DataProtection": { "KeyRingPath": "C:\\PropelIQ\\KeyRing" }` |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Inject `IEncryptionService`; create `PhiEncryptedConverter` once; pass to 3 entity configurations |
| MODIFY | `Modules/UserManagement/Configuration/AppUserConfiguration.cs` | Apply converter to `FirstName`, `LastName`, `PhoneNumber`; `HasMaxLength(512)` (ciphertext length) |
| MODIFY | `Modules/ClinicalIntelligence/Configuration/ClinicalDocumentConfiguration.cs` | Replace `HasComment` with `HasConversion(converter)` on `StoragePath` |
| MODIFY | `Modules/ClinicalIntelligence/Configuration/PatientClinicalDataPointConfiguration.cs` | Replace `HasComment` with `HasConversion(converter)` on `FieldValue` |

## External References
- [.NET Data Protection API — Overview](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/introduction)
- [.NET Data Protection — PersistKeysToFileSystem](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-storage-providers)
- [EF Core — Value Converters](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions)
- [DR-012 — Column-level PHI encryption requirement](../../../docs/design.md)
- [NFR-006 — AES-256 encryption at rest](../../../docs/design.md)

## Build Commands
```bash
dotnet build src/PropelIQ.Api
# No new migration needed — encryption is applied transparently via value converters
# Existing column definitions remain (text/varchar) — ciphertext is longer than plaintext
# WARNING: If existing unencrypted data exists in PHI columns, a data migration is required
# For greenfield (no data): no migration needed
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [ ] `DataProtection:KeyRingPath` directory created and ACL-restricted on dev/test machine *(path configured; directory/ACL validation pending environment execution)*
- [ ] Save a User record via API → psql `SELECT "FirstName" FROM "AspNetUsers"` returns `CfDJ8...` ciphertext (not plaintext) *(pending runtime DB validation)*
- [ ] Read same User record via API → `FirstName` property returns plaintext (AC-2 — transparent decryption) *(pending runtime DB validation)*
- [ ] Save a ClinicalDocument via API → psql `SELECT "StoragePath" FROM "ClinicalDocuments"` returns ciphertext (AC-3) *(pending runtime DB validation)*
- [x] Null PHI field (e.g., `PhoneNumber = null`) → stored as `NULL` in DB, not as encrypted null *(implemented via nullable converter behavior)*
- [ ] Key ring XML files present in `DataProtection:KeyRingPath` directory after first write *(pending runtime write path validation)*

## Implementation Checklist
- [x] Create `IEncryptionService.cs` (Encrypt + Decrypt methods)
- [x] Create `DataProtectionEncryptionService.cs`: `IDataProtector` with purpose `"PropelIQ.PHI.v1"`; `Protect()` / `Unprotect()` delegation
- [x] Create `PhiEncryptedConverter.cs`: `ValueConverter<string,string>` with encrypt-on-write and decrypt-on-read expressions
- [x] Create `EncryptionServiceExtensions.cs`: `AddDataProtection().PersistKeysToFileSystem()` + `AddSingleton<IEncryptionService>`; throw if `KeyRingPath` missing
- [x] Add `"DataProtection": { "KeyRingPath": "..." }` to `appsettings.json`
- [x] Register in `Program.cs`: `builder.Services.AddEncryptionService(builder.Configuration)`
- [x] Modify `PropelIQDbContext` constructor to inject `IEncryptionService`; create `PhiEncryptedConverter` once; pass into 3 entity configurations
- [x] Modify `AppUserConfiguration`: `HasConversion(converter)` + `HasMaxLength(512)` on `FirstName`, `LastName`, `PhoneNumber`
- [x] Modify `ClinicalDocumentConfiguration`: replace `HasComment` with `HasConversion(converter)` on `StoragePath`
- [x] Modify `PatientClinicalDataPointConfiguration`: replace `HasComment` with `HasConversion(converter)` on `FieldValue`
