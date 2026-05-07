---
title: "Task 001 – ASP.NET Core Identity + JWT Access & Refresh Token Issuance"
task_id: "task_001"
story_id: "us_004"
epic: "EP-TECH"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_004 — JWT + ASP.NET Core Identity + RBAC Skeleton
- **Story Location:** .propel/context/tasks/EP-TECH/us_004/us_004.md
- **Acceptance Criteria:**
  - AC-1: Valid login request → ASP.NET Core Identity authenticates → response contains JWT (15-min expiry) + refresh token; both signed with a server-side secret stored in environment variables.
  - AC-4: Expired access token + valid refresh token presented to `POST /api/v1/auth/refresh` → new access token + rotated refresh token issued; old refresh token immediately invalidated.
- **Edge Cases:**
  - JWT signing secret rotated mid-operation → all existing tokens are invalidated; users must re-authenticate; the rotation event is logged at WARN level.
  - Refresh token replay attack (reused after rotation) → entire refresh token family is invalidated; account flagged in audit log.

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

> Backend infrastructure task — no user-facing UI involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| Identity | Microsoft.AspNetCore.Identity.EntityFrameworkCore | 8.x |
| JWT | Microsoft.AspNetCore.Authentication.JwtBearer | 8.x |
| ORM | EF Core 8 + Npgsql.EntityFrameworkCore.PostgreSQL | 8.x |
| Logging | Serilog | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> `Microsoft.AspNetCore.Authentication.JwtBearer` 8.x is the locked JWT middleware for .NET 8. `Microsoft.AspNetCore.Identity.EntityFrameworkCore` integrates ASP.NET Core Identity with the PostgreSQL-backed `PropelIQDbContext` established in us_003/task_001. Refresh tokens are stored in a dedicated `RefreshTokens` table rather than in-memory to survive restarts.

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
Configure ASP.NET Core Identity backed by PostgreSQL and implement stateless JWT authentication with refresh token rotation (TR-008, NFR-008). This task establishes the auth foundation that every feature endpoint in subsequent epics depends on.

Key deliverables:
1. **`AppUser` entity** extending `IdentityUser` — adds `FirstName`, `LastName`, `CreatedAt` columns to the Identity user table.
2. **`RefreshToken` entity + EF Core table** — stores the family, token hash, expiry, and revocation status per token. Enables replay detection and family-based invalidation.
3. **`JwtService`** — generates signed JWT access tokens (15-min, HS256) using the secret from `JWT__SecretKey` environment variable; generates cryptographically random refresh tokens.
4. **`POST /api/v1/auth/login` endpoint** — validates credentials via `UserManager`, issues JWT + refresh token (AC-1).
5. **`POST /api/v1/auth/refresh` endpoint** — validates refresh token, rotates (issues new pair), invalidates old; detects replay and invalidates entire family (AC-4, edge case).
6. **JWT Bearer middleware registered in `Program.cs`** — validates every incoming Bearer token against the signing key, issuer, and audience.

> `appsettings.json` holds placeholder JWT config only. Production secrets go via Windows environment variable `JWT__SecretKey` (double-underscore for IIS environment variable override of nested JSON keys).

## Dependent Tasks
- **us_002/task_001** — Foundational — `Program.cs` and project scaffold must exist.
- **us_003/task_001** — Foundational — `PropelIQDbContext` and PostgreSQL connection must be configured before Identity tables can be migrated.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Entities/AppUser.cs` | Backend — Identity user entity |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Entities/RefreshToken.cs` | Backend — Refresh token entity with family + revocation |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/JwtService.cs` | Backend — JWT generation + refresh token generation |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Backend — Login + refresh endpoints |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/LoginRequest.cs` | Backend — Input model for login |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Models/TokenResponse.cs` | Backend — Output model: access token + refresh token |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Extend from `IdentityDbContext<AppUser>`; add `DbSet<RefreshToken>` |
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Backend — Add Identity + JWT Bearer NuGet packages |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Register Identity, JWT Bearer authentication, IDbSet<RefreshToken> |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — Add `Jwt` section (Issuer, Audience, ExpiryMinutes placeholder; no secret) |
| MODIFY | `src/PropelIQ.Api/appsettings.Development.json` | Backend — Add `Jwt:SecretKey` placeholder (32+ char random string) |
| CREATE | EF Core migration (auto-named by `dotnet ef`) | Database — Identity tables + RefreshTokens table |

## Implementation Plan

1. **Add NuGet packages**
   ```bash
   cd src/PropelIQ.Api
   dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 8.*
   dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.*
   ```

2. **Define `AppUser` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Entities/AppUser.cs
   using Microsoft.AspNetCore.Identity;

   namespace PropelIQ.Api.Modules.UserManagement.Entities;

   public class AppUser : IdentityUser
   {
       public string FirstName { get; set; } = string.Empty;
       public string LastName { get; set; } = string.Empty;
       public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
   }
   ```

3. **Define `RefreshToken` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Entities/RefreshToken.cs
   namespace PropelIQ.Api.Modules.UserManagement.Entities;

   public class RefreshToken
   {
       public Guid Id { get; set; } = Guid.NewGuid();
       public string UserId { get; set; } = string.Empty;
       public string TokenHash { get; set; } = string.Empty;     // SHA-256 of the raw token
       public string FamilyId { get; set; } = string.Empty;      // Groups a token lineage
       public DateTime ExpiresAt { get; set; }
       public bool IsRevoked { get; set; } = false;
       public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

       public AppUser User { get; set; } = null!;
   }
   ```
   The `FamilyId` groups all tokens descended from a single login event. On replay detection, all tokens sharing the same `FamilyId` are revoked in one query.

4. **Extend `PropelIQDbContext`**
   ```csharp
   // Update: src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs
   using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   public class PropelIQDbContext : IdentityDbContext<AppUser>
   {
       public PropelIQDbContext(DbContextOptions<PropelIQDbContext> options) : base(options) { }

       public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

       protected override void OnModelCreating(ModelBuilder builder)
       {
           base.OnModelCreating(builder);
           builder.Entity<RefreshToken>()
               .HasIndex(t => t.TokenHash)
               .IsUnique();
           builder.Entity<RefreshToken>()
               .HasIndex(t => t.FamilyId);
       }
   }
   ```

5. **Implement `JwtService`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Services/JwtService.cs
   using System.IdentityModel.Tokens.Jwt;
   using System.Security.Claims;
   using System.Security.Cryptography;
   using System.Text;
   using Microsoft.Extensions.Configuration;
   using Microsoft.IdentityModel.Tokens;
   using PropelIQ.Api.Modules.UserManagement.Entities;

   namespace PropelIQ.Api.Modules.UserManagement.Services;

   public class JwtService
   {
       private readonly IConfiguration _config;

       public JwtService(IConfiguration config) => _config = config;

       public string GenerateAccessToken(AppUser user, IList<string> roles)
       {
           var secretKey = _config["Jwt:SecretKey"]
               ?? throw new InvalidOperationException("Jwt:SecretKey not configured.");
           var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
           var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

           var claims = new List<Claim>
           {
               new(JwtRegisteredClaimNames.Sub, user.Id),
               new(JwtRegisteredClaimNames.Email, user.Email!),
               new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
           };
           claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

           var token = new JwtSecurityToken(
               issuer: _config["Jwt:Issuer"],
               audience: _config["Jwt:Audience"],
               claims: claims,
               expires: DateTime.UtcNow.AddMinutes(15),  // NFR-008: 15-min expiry
               signingCredentials: creds);

           return new JwtSecurityTokenHandler().WriteToken(token);
       }

       public (string rawToken, string tokenHash) GenerateRefreshToken()
       {
           var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
           var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
           return (raw, hash);
       }

       public string HashToken(string rawToken)
           => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
   }
   ```
   Only the **hash** of the refresh token is stored in the database — never the raw value. This prevents database compromise from leaking usable tokens (OWASP A02: Cryptographic Failures).

6. **Implement `AuthController`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs
   [ApiController]
   [Route("api/v1/auth")]
   public class AuthController : ControllerBase
   {
       // POST /api/v1/auth/login
       [HttpPost("login")]
       public async Task<IActionResult> Login([FromBody] LoginRequest request) { ... }

       // POST /api/v1/auth/refresh
       [HttpPost("refresh")]
       public async Task<IActionResult> Refresh([FromBody] RefreshRequest request) { ... }
   }
   ```
   Login flow: `SignInManager.CheckPasswordSignInAsync` → on success, generate JWT + refresh token → persist `RefreshToken` entity (hash, familyId, 7-day expiry) → return `TokenResponse`.
   Refresh flow: look up `RefreshToken` by hash → if revoked, revoke entire family + return 401 → if valid, revoke old + create new token pair with same `FamilyId` → return `TokenResponse`.

7. **Register Identity + JWT in `Program.cs`**
   ```csharp
   builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
   {
       options.Password.RequireDigit = true;
       options.Password.RequiredLength = 8;
       options.Lockout.MaxFailedAccessAttempts = 5;          // AC-5 prerequisite
       options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
       options.Lockout.AllowedForNewUsers = true;
   })
   .AddEntityFrameworkStores<PropelIQDbContext>()
   .AddDefaultTokenProviders();

   var jwtSecret = builder.Configuration["Jwt:SecretKey"]
       ?? throw new InvalidOperationException("Jwt:SecretKey must be set.");

   builder.Services.AddAuthentication(options =>
   {
       options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
       options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
   })
   .AddJwtBearer(options =>
   {
       options.TokenValidationParameters = new TokenValidationParameters
       {
           ValidateIssuerSigningKey = true,
           IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
           ValidateIssuer = true,
           ValidIssuer = builder.Configuration["Jwt:Issuer"],
           ValidateAudience = true,
           ValidAudience = builder.Configuration["Jwt:Audience"],
           ValidateLifetime = true,
           ClockSkew = TimeSpan.Zero    // Strict 15-min; no drift tolerance
       };
   });

   builder.Services.AddAuthorization();
   builder.Services.AddScoped<JwtService>();
   ```
   `ClockSkew = TimeSpan.Zero` enforces the 15-minute boundary with no tolerance — required by NFR-008.

8. **Add JWT config to `appsettings`**
   `appsettings.json`:
   ```json
   {
     "Jwt": {
       "Issuer": "PropelIQ",
       "Audience": "PropelIQ-Client",
       "ExpiryMinutes": 15,
       "SecretKey": ""
     }
   }
   ```
   `appsettings.Development.json`:
   ```json
   {
     "Jwt": {
       "SecretKey": "PLACEHOLDER-REPLACE-WITH-32PLUS-CHAR-RANDOM-SECRET"
     }
   }
   ```
   Production: set `JWT__SecretKey` as a Windows environment variable (IIS environment variable override using `__` double-underscore notation).

9. **Create EF Core migration**
   ```bash
   dotnet ef migrations add AddIdentityAndRefreshTokens --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```
   Migration creates: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`, `RefreshTokens`.

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── PropelIQ.Api.csproj            ← MODIFY
│       ├── Program.cs                      ← MODIFY
│       ├── appsettings.json               ← MODIFY
│       ├── appsettings.Development.json   ← MODIFY
│       ├── Infrastructure/
│       │   └── Data/
│       │       └── PropelIQDbContext.cs   ← MODIFY (extend IdentityDbContext)
│       └── Modules/
│           └── UserManagement/            ← CREATE Entities/, Services/, Controllers/, Models/
└── README.md
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `PropelIQ.Api.csproj` | Add Identity + JWT Bearer NuGet packages |
| CREATE | `Modules/UserManagement/Entities/AppUser.cs` | IdentityUser subclass with FirstName, LastName, CreatedAt |
| CREATE | `Modules/UserManagement/Entities/RefreshToken.cs` | RefreshToken with FamilyId, TokenHash (SHA-256), IsRevoked |
| CREATE | `Modules/UserManagement/Services/JwtService.cs` | Access token generation (15-min HS256) + refresh token generation (random bytes SHA-256 hashed) |
| CREATE | `Modules/UserManagement/Controllers/AuthController.cs` | POST /api/v1/auth/login, POST /api/v1/auth/refresh |
| CREATE | `Modules/UserManagement/Models/LoginRequest.cs` | Login input model (Email, Password) |
| CREATE | `Modules/UserManagement/Models/TokenResponse.cs` | Output model (AccessToken, RefreshToken, ExpiresIn) |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Change base to `IdentityDbContext<AppUser>`; add `DbSet<RefreshToken>` |
| MODIFY | `Program.cs` | AddIdentity, AddAuthentication/JwtBearer, AddAuthorization, AddScoped<JwtService> |
| MODIFY | `appsettings.json` | Jwt section (Issuer, Audience, ExpiryMinutes — no secret) |
| MODIFY | `appsettings.Development.json` | Jwt:SecretKey placeholder |
| CREATE | EF Core migration | Identity + RefreshTokens tables |

## External References
- [ASP.NET Core Identity with EF Core — .NET 8 docs](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-8.0)
- [JWT Bearer Authentication in ASP.NET Core 8](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn?view=aspnetcore-8.0)
- [Refresh token rotation pattern — Microsoft Identity](https://learn.microsoft.com/en-us/azure/active-directory/develop/access-tokens#token-expiration)
- [OWASP — JWT Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/JSON_Web_Token_for_Java_Cheat_Sheet.html)
- [Npgsql.EntityFrameworkCore.PostgreSQL — Identity integration](https://www.npgsql.org/efcore/index.html)

## Build Commands
```bash
# Add NuGet packages
cd src/PropelIQ.Api
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 8.*
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.*

# Create and apply Identity migration
dotnet ef migrations add AddIdentityAndRefreshTokens --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api

# Build verification
dotnet build src/PropelIQ.Api

# Run and validate login endpoint
dotnet run --project src/PropelIQ.Api
# POST /api/v1/auth/login with valid credentials → expect 200 with AccessToken + RefreshToken
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0 after adding Identity + JWT Bearer packages
- [ ] `dotnet ef migrations add` succeeds and generates Identity tables + `RefreshTokens` table in the migration file
- [ ] `POST /api/v1/auth/login` with valid credentials returns HTTP 200 with `AccessToken` (JWT, 15-min exp) and `RefreshToken`
- [ ] Decoded JWT contains `sub`, `email`, `role` claims; `exp` is 15 minutes from issue time; issuer and audience match config
- [ ] `POST /api/v1/auth/refresh` with a valid refresh token returns new token pair; old refresh token hash is `IsRevoked = true` in database
- [ ] `POST /api/v1/auth/refresh` with an already-used refresh token returns HTTP 401 and all tokens in the same `FamilyId` are revoked
- [x] `Jwt:SecretKey` is **not** present in committed `appsettings.json` (empty placeholder only)
- [x] `RefreshToken.TokenHash` is SHA-256 of the raw token — raw value is never persisted to DB

## Implementation Checklist
- [x] Run `dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 8.*`
- [x] Run `dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.*`
- [x] Create `AppUser.cs` extending `IdentityUser` with `FirstName`, `LastName`, `CreatedAt`
- [x] Create `RefreshToken.cs` with `FamilyId`, `TokenHash` (SHA-256), `ExpiresAt`, `IsRevoked`
- [x] Extend `PropelIQDbContext` from `IdentityDbContext<AppUser>`; add `DbSet<RefreshToken>`; add unique index on `TokenHash`, index on `FamilyId`
- [x] Implement `JwtService.GenerateAccessToken` (HS256, 15-min, ClockSkew=Zero, role claims)
- [x] Implement `JwtService.GenerateRefreshToken` (cryptographic random bytes; returns raw + SHA-256 hash)
- [x] Implement `POST /api/v1/auth/login` — validate credentials → issue JWT + persist hashed refresh token
- [x] Implement `POST /api/v1/auth/refresh` — validate hash → replay detection (revoke family) → rotate token pair
- [x] Register Identity, JWT Bearer (ClockSkew=TimeSpan.Zero), and Authorization in `Program.cs`
- [x] Add `Jwt` section to `appsettings.json` (no secret); add placeholder secret to `appsettings.Development.json`
- [ ] Run `dotnet ef migrations add AddIdentityAndRefreshTokens` and `dotnet ef database update`
