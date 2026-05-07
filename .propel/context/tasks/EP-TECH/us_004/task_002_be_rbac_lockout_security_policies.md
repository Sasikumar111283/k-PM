---
title: "Task 002 – RBAC Middleware, Role Seeding, Account Lockout & Security Policies"
task_id: "task_002"
story_id: "us_004"
epic: "EP-TECH"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 5
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_004 — JWT + ASP.NET Core Identity + RBAC Skeleton
- **Story Location:** .propel/context/tasks/EP-TECH/us_004/us_004.md
- **Acceptance Criteria:**
  - AC-2: JWT access token in `Authorization: Bearer` header → RBAC middleware validates token and enforces the `Role` claim before the controller executes.
  - AC-3: Patient-role JWT against a Staff-only endpoint (e.g., `POST /api/v1/queue`) → HTTP 403 Forbidden; no controller action is invoked.
  - AC-5: 5 consecutive failed login attempts for the same account → account locked → subsequent requests return HTTP 401 with "Account locked" error until Admin or email-based unlock.
- **Edge Cases:**
  - JWT signing secret rotated mid-operation → all existing tokens invalidated; WARN logged.
  - Refresh token replay attack → entire family revoked; account flagged in audit log (Serilog WARNING with userId + familyId).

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
| Authorization | ASP.NET Core Authorization (built-in) | 8.x |
| Identity | Microsoft.AspNetCore.Identity.EntityFrameworkCore | 8.x |
| Logging | Serilog | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> No additional NuGet packages are required — ASP.NET Core 8's built-in authorization middleware provides policy-based RBAC via `[Authorize(Roles = "...")]` and `AddAuthorization()`. Role definitions are seeded at startup using `RoleManager<IdentityRole>`. Account lockout is configured via `IdentityOptions.Lockout` registered in `Program.cs` in task_001.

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
Build the RBAC enforcement layer on top of the JWT auth foundation from task_001 (TR-008, NFR-007, NFR-011). This task delivers:

1. **Role seeding** — Ensures the three system roles (`Patient`, `Staff`, `Admin`) exist in `AspNetRoles` on every startup via an idempotent `RoleSeeder` service.
2. **RBAC middleware wiring** — `app.UseAuthentication()` + `app.UseAuthorization()` registered in the correct pipeline order in `Program.cs`; `[Authorize]` and `[Authorize(Roles = "Staff")]` decoration verified on a smoke-test probe endpoint.
3. **Probe endpoints** — A pair of minimal API endpoints (`GET /api/v1/probe/authenticated` + `GET /api/v1/probe/staff-only`) used exclusively in development/testing to validate RBAC enforcement without implementing real feature endpoints.
4. **Account lockout response** — Custom `IAuthorizationMiddlewareResultHandler` overrides the default lockout behavior to return HTTP 401 with JSON body `{ "error": "Account locked" }` instead of the default redirect.
5. **Security audit logging** — Serilog enriched log entries for: failed login (WARN), account locked (WARN), refresh token replay detected (WARN + flagged in `SecurityAuditLog` table).
6. **`SecurityAuditLog` entity + EF Core table** — Stores actor, action, timestamp, IP address, affected userId; supports FR-005 (immutable audit log for patient data access and staff actions).

The security boundary established here is the prerequisite for every feature endpoint in EP-001 through EP-011.

## Dependent Tasks
- **us_004/task_001** — Same-story prerequisite — Identity, JWT Bearer auth, and `AppUser` entity must exist before roles can be seeded or RBAC middleware can execute.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Services/RoleSeeder.cs` | Backend — Idempotent startup role seeding (Patient, Staff, Admin) |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Entities/SecurityAuditLog.cs` | Backend — Audit log entity (actor, action, userId, IP, timestamp) |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/Controllers/ProbeController.cs` | Backend — Smoke-test RBAC probe endpoints (dev only) |
| CREATE | `src/PropelIQ.Api/Infrastructure/Security/LockoutResponseHandler.cs` | Backend — Custom 401 JSON response on locked account |
| MODIFY | `src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs` | Backend — Add `DbSet<SecurityAuditLog>` |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Wire UseAuthentication + UseAuthorization; register RoleSeeder; call seed on startup |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Backend — Add Serilog WARN on failed login, lockout detection, replay attack family revocation + audit log write |
| CREATE | EF Core migration (auto-named by `dotnet ef`) | Database — `SecurityAuditLogs` table |

## Implementation Plan

1. **Create the three system roles via `RoleSeeder`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Services/RoleSeeder.cs
   namespace PropelIQ.Api.Modules.UserManagement.Services;

   public class RoleSeeder
   {
       private static readonly string[] Roles = ["Patient", "Staff", "Admin"];

       public static async Task SeedAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
       {
           foreach (var role in Roles)
           {
               if (!await roleManager.RoleExistsAsync(role))
               {
                   var result = await roleManager.CreateAsync(new IdentityRole(role));
                   if (result.Succeeded)
                       logger.LogInformation("Role '{Role}' created.", role);
                   else
                       logger.LogError("Failed to create role '{Role}': {Errors}", role,
                           string.Join(", ", result.Errors.Select(e => e.Description)));
               }
           }
       }
   }
   ```
   `SeedAsync` is idempotent — safe to call on every startup. Roles are static system constants; no dynamic role creation is permitted at runtime (NFR-007 anti-escalation guarantee).

2. **Define `SecurityAuditLog` entity**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Entities/SecurityAuditLog.cs
   namespace PropelIQ.Api.Modules.UserManagement.Entities;

   public class SecurityAuditLog
   {
       public Guid Id { get; set; } = Guid.NewGuid();
       public string Action { get; set; } = string.Empty;      // e.g., "LOGIN_FAILED", "ACCOUNT_LOCKED", "TOKEN_REPLAY"
       public string? ActorUserId { get; set; }
       public string? AffectedUserId { get; set; }
       public string? IpAddress { get; set; }
       public string? Details { get; set; }                     // JSON blob for structured context
       public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
   }
   ```
   `SecurityAuditLog` rows are INSERT-only — no UPDATE or DELETE is issued by the application (FR-005: immutable, tamper-evident audit log). Enforce this via `HasNoKey()` override NOT used — table has PK so EF Core works normally, but application code must never call `Update`/`Remove` on this entity.

3. **Register `DbSet<SecurityAuditLog>` in `PropelIQDbContext`**
   ```csharp
   public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();
   ```

4. **Implement custom lockout response handler**
   ASP.NET Core's default behavior on a forbidden/locked account is to redirect — override for API responses:
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Security/LockoutResponseHandler.cs
   using Microsoft.AspNetCore.Authorization;
   using Microsoft.AspNetCore.Authorization.Policy;

   namespace PropelIQ.Api.Infrastructure.Security;

   public class LockoutResponseHandler : IAuthorizationMiddlewareResultHandler
   {
       private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

       public async Task HandleAsync(RequestDelegate next, HttpContext context,
           AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
       {
           if (authorizeResult.Forbidden && authorizeResult.AuthorizationFailure is not null)
           {
               context.Response.StatusCode = StatusCodes.Status403Forbidden;
               await context.Response.WriteAsJsonAsync(new { error = "Access denied." });
               return;
           }

           if (!authorizeResult.Succeeded && !context.User.Identity?.IsAuthenticated == true)
           {
               context.Response.StatusCode = StatusCodes.Status401Unauthorized;
               await context.Response.WriteAsJsonAsync(new { error = "Account locked." });
               return;
           }

           await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
       }
   }
   ```
   Registration in `Program.cs`: `builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, LockoutResponseHandler>();`

5. **Add RBAC-secured probe endpoints in `ProbeController`**
   ```csharp
   // src/PropelIQ.Api/Modules/UserManagement/Controllers/ProbeController.cs
   [ApiController]
   [Route("api/v1/probe")]
   public class ProbeController : ControllerBase
   {
       [HttpGet("authenticated")]
       [Authorize]           // Any valid JWT — Patient, Staff, or Admin
       public IActionResult Authenticated()
           => Ok(new { message = "Token valid.", role = User.FindFirstValue(ClaimTypes.Role) });

       [HttpGet("staff-only")]
       [Authorize(Roles = "Staff,Admin")]   // AC-3 validation target
       public IActionResult StaffOnly()
           => Ok(new { message = "Staff access confirmed." });
   }
   ```
   These endpoints are the canonical verification targets for AC-2 (any JWT → 200 on `/authenticated`) and AC-3 (Patient JWT → 403 on `/staff-only`). They impose no business logic and can be removed or restricted to Development environment after initial validation.

6. **Update `AuthController` with lockout detection and audit logging**
   In `Login` method, after `SignInManager.CheckPasswordSignInAsync`:
   ```csharp
   if (result.IsLockedOut)
   {
       _logger.LogWarning("Account locked for user {UserId}. IP: {IP}", user.Id, HttpContext.Connection.RemoteIpAddress);
       await _auditLog.RecordAsync("ACCOUNT_LOCKED", actorUserId: user.Id, ip: ipAddress, details: null);
       return Unauthorized(new { error = "Account locked." });  // AC-5
   }
   if (!result.Succeeded)
   {
       _logger.LogWarning("Failed login attempt for {Email}. IP: {IP}", request.Email, ipAddress);
       await _auditLog.RecordAsync("LOGIN_FAILED", actorUserId: user?.Id, ip: ipAddress);
       return Unauthorized(new { error = "Invalid credentials." });
   }
   ```
   In `Refresh` method, on replay detection (token already revoked):
   ```csharp
   // Replay detected — revoke entire family
   var familyTokens = await _db.RefreshTokens
       .Where(t => t.FamilyId == existingToken.FamilyId && !t.IsRevoked)
       .ToListAsync(cancellationToken);
   familyTokens.ForEach(t => t.IsRevoked = true);
   await _db.SaveChangesAsync(cancellationToken);

   _logger.LogWarning("Refresh token replay detected. FamilyId: {FamilyId}, UserId: {UserId}", 
       existingToken.FamilyId, existingToken.UserId);
   await _auditLog.RecordAsync("TOKEN_REPLAY", actorUserId: existingToken.UserId,
       ip: ipAddress, details: $"{{\"familyId\":\"{existingToken.FamilyId}\"}}");
   return Unauthorized(new { error = "Token reuse detected. Please log in again." });
   ```

7. **Wire middleware pipeline and startup seeding in `Program.cs`**
   ```csharp
   // After app = builder.Build() — CRITICAL ORDER
   app.UseAuthentication();  // Must come before UseAuthorization
   app.UseAuthorization();

   // Startup role seeding (idempotent)
   using (var scope = app.Services.CreateScope())
   {
       var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
       var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
       await RoleSeeder.SeedAsync(roleManager, logger);
   }
   ```
   **Middleware order is safety-critical** — `UseAuthentication` must precede `UseAuthorization`. Reversing the order causes all `[Authorize]` attributes to return 401 regardless of token validity.

8. **Create EF Core migration for `SecurityAuditLogs`**
   ```bash
   dotnet ef migrations add AddSecurityAuditLog --project src/PropelIQ.Api
   dotnet ef database update --project src/PropelIQ.Api
   ```

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── Program.cs                                   ← MODIFY: add middleware + seeder
│       ├── Infrastructure/
│       │   ├── Data/
│       │   │   └── PropelIQDbContext.cs                 ← MODIFY: add DbSet<SecurityAuditLog>
│       │   └── Security/                                ← CREATE
│       └── Modules/
│           └── UserManagement/
│               ├── Entities/
│               │   ├── AppUser.cs                       ← created by task_001
│               │   └── RefreshToken.cs                  ← created by task_001
│               ├── Services/
│               │   └── JwtService.cs                    ← created by task_001
│               └── Controllers/
│                   └── AuthController.cs                ← created by task_001; MODIFY
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Modules/UserManagement/Services/RoleSeeder.cs` | Idempotent role seeding: Patient, Staff, Admin |
| CREATE | `Modules/UserManagement/Entities/SecurityAuditLog.cs` | INSERT-only audit log: action, actorUserId, ip, details, timestamp |
| CREATE | `Modules/UserManagement/Controllers/ProbeController.cs` | RBAC probe endpoints: GET /api/v1/probe/authenticated + /staff-only |
| CREATE | `Infrastructure/Security/LockoutResponseHandler.cs` | Custom IAuthorizationMiddlewareResultHandler returning JSON 401/403 |
| MODIFY | `Infrastructure/Data/PropelIQDbContext.cs` | Add `DbSet<SecurityAuditLog>` |
| MODIFY | `Program.cs` | `UseAuthentication()` → `UseAuthorization()` middleware order; startup RoleSeeder call; register LockoutResponseHandler |
| MODIFY | `Modules/UserManagement/Controllers/AuthController.cs` | Lockout detection (AC-5); replay audit log WARN; family revocation |
| CREATE | EF Core migration | `SecurityAuditLogs` table |

## External References
- [ASP.NET Core authorization policies — .NET 8](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-8.0)
- [Role-based authorization in ASP.NET Core 8](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/roles?view=aspnetcore-8.0)
- [ASP.NET Core Identity — account lockout](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-8.0#lockout)
- [IAuthorizationMiddlewareResultHandler — custom authorization response](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/customizingauthorizationmiddlewareresponse?view=aspnetcore-8.0)
- [OWASP — Broken Access Control (A01:2021)](https://owasp.org/Top10/A01_2021-Broken_Access_Control/)
- [OWASP — Authentication Cheat Sheet — Lockout Policy](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html#account-lockout)

## Build Commands
```bash
# Create SecurityAuditLog migration
dotnet ef migrations add AddSecurityAuditLog --project src/PropelIQ.Api
dotnet ef database update --project src/PropelIQ.Api

# Build
dotnet build src/PropelIQ.Api

# AC-2 validation — any valid JWT should return 200
# curl -H "Authorization: Bearer <PATIENT_JWT>" GET /api/v1/probe/authenticated

# AC-3 validation — Patient JWT against staff-only endpoint must return 403
# curl -H "Authorization: Bearer <PATIENT_JWT>" GET /api/v1/probe/staff-only

# AC-5 validation — 6 failed login attempts must return 401 {"error":"Account locked."}
```

## Implementation Validation Strategy
- [x] `dotnet build` exits code 0
- [ ] On startup, Serilog logs `Role 'Patient' created.`, `Role 'Staff' created.`, `Role 'Admin' created.` (on first run) or silent on subsequent runs (idempotent)
- [ ] `GET /api/v1/probe/authenticated` with a valid Patient JWT returns HTTP 200 (AC-2)
- [ ] `GET /api/v1/probe/staff-only` with a Patient-role JWT returns HTTP 403 Forbidden (AC-3)
- [ ] `GET /api/v1/probe/staff-only` with a Staff-role JWT returns HTTP 200 (AC-2 + AC-3 boundary)
- [ ] 6th consecutive failed login attempt returns HTTP 401 `{"error": "Account locked."}` (AC-5)
- [ ] Serilog emits `LogWarning` for `ACCOUNT_LOCKED` event with userId and IP
- [ ] `SecurityAuditLogs` table has an INSERT record for the lockout event
- [ ] Refresh token replay: second use of the same refresh token revokes all tokens in the family; Serilog emits WARN with `FamilyId`

## Implementation Checklist
- [x] Create `RoleSeeder.cs` with idempotent seeding of Patient, Staff, Admin roles
- [x] Create `SecurityAuditLog.cs` entity (INSERT-only; Guid PK, action, actorUserId, ip, details, occurredAt)
- [x] Add `DbSet<SecurityAuditLog>` to `PropelIQDbContext`
- [x] Create `LockoutResponseHandler.cs` implementing `IAuthorizationMiddlewareResultHandler` (JSON 401 on lockout, JSON 403 on forbidden)
- [x] Create `ProbeController.cs` with `GET /api/v1/probe/authenticated` ([Authorize]) and `GET /api/v1/probe/staff-only` ([Authorize(Roles = "Staff,Admin")])
- [x] Register `LockoutResponseHandler` as `IAuthorizationMiddlewareResultHandler` singleton in `Program.cs`
- [x] Wire `app.UseAuthentication()` → `app.UseAuthorization()` (correct order) in `Program.cs`
- [x] Wire startup `RoleSeeder.SeedAsync` call in `Program.cs` after `app.Build()`
- [x] Update `AuthController.Login` to detect `IsLockedOut` → return 401 `{"error":"Account locked."}` + WARN log + audit record
- [x] Update `AuthController.Refresh` to detect replay → revoke family → WARN log + audit record → return 401
- [ ] Run `dotnet ef migrations add AddSecurityAuditLog` and `dotnet ef database update`
