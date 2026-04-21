# Task - task_001_be_rbac_authorization_handler

## Requirement Reference

- User Story: [US_002](.propel/context/tasks/EP-001/us_002/us_002.md)
- Story Location: `.propel/context/tasks/EP-001/us_002/us_002.md`
- Acceptance Criteria:
  - AC-1: Three role policies (`PatientOnly`, `StaffOnly`, `AdminOnly`) registered at startup with distinct, non-overlapping permission claims; all API controllers carry `[Authorize(Policy = "...")]` decorators.
  - AC-2: Authenticated Patient calling a Staff-only endpoint → HTTP 403 with `{"error": "Access denied — insufficient role permissions"}` + `UnauthorizedAccessAttempt` AuditLog entry (userId, resource, timestamp).
  - AC-3: Authenticated Staff calling an Admin-only endpoint → HTTP 403 + `UnauthorizedAccessAttempt` AuditLog entry (userId, endpoint, client IP).
  - AC-5: Staff JWT role claim MUST NOT be elevated to Admin under any path; malformed/invalid JWT signature → HTTP 401.
- Edge Cases:
  - No role claim in JWT → HTTP 401 (unverified identity, not 403).
  - Unknown/future role (e.g., `Provider`) with no matching policy → HTTP 403 until policy is registered.
  - Concurrent policy re-registration at startup → idempotent via DI scoping (silently ignored).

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

## Applicable Technology Stack

| Layer | Technology | Version |
|-------|------------|---------|
| Frontend | N/A | N/A |
| Backend | ASP.NET Core | 9.0 |
| ORM | EF Core | 9.0 |
| Database | PostgreSQL | 16.x |
| Auth Framework | ASP.NET Core Identity | 9.0 |
| AI/ML | N/A | N/A |
| Vector Store | N/A | N/A |
| AI Gateway | N/A | N/A |
| Mobile | N/A | N/A |

**Note**: All code and libraries MUST be compatible with versions above.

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

Implements a custom `IAuthorizationMiddlewareResultHandler` that intercepts ASP.NET Core authorization failures and returns a uniform JSON 403 Forbidden response body (`{"error": "Access denied — insufficient role permissions"}`). All authorization failures are written to the AuditLog as `UnauthorizedAccessAttempt` events capturing the authenticated userId, attempted resource path, and client IP address. Additionally, this task ensures every bounded-module controller carries the correct `[Authorize(Policy = "...")]` decorator and verifies that no path exists for a lower-privileged role claim to satisfy a higher-privileged policy (privilege escalation prevention). It builds directly on the RBAC policy registration and JWT bearer setup delivered in `task_002_be_auth_api.md` (US_001).

> **Policy naming note**: US_002 AC-1 references `PatientPolicy / StaffPolicy / AdminPolicy`. The existing `Program.cs` implementation (from US_001 task_002) registers these as `PatientOnly / StaffOnly / AdminOnly`. This task aligns with the existing names to preserve consistency; the AC is satisfied by the behaviour, not the literal string.

## Dependent Tasks

- `EP-001/us_001/task_002_be_auth_api.md` — JWT bearer authentication, RBAC policy registration (`PatientOnly`, `StaffOnly`, `AdminOnly`), and `JwtBearerEvents.OnChallenge` (401 for invalid/expired tokens) must be implemented before this task.
- `EP-001/us_001/task_003_db_user_schema.md` — `AuditLog` entity, `AppDbContext`, and EF Core migrations must be applied for audit log writes.

## Impacted Components

| Component | Action | Notes |
|-----------|--------|-------|
| `Middleware/RbacAuthorizationHandler.cs` | CREATE | Custom `IAuthorizationMiddlewareResultHandler` returning HTTP 403 JSON + writing `UnauthorizedAccessAttempt` to AuditLog |
| `Program.cs` | MODIFY | Register `RbacAuthorizationHandler` as singleton replacement for default handler |
| `Controllers/AuthController.cs` | VERIFY | Confirm `[Authorize]` decorators present; no changes expected as auth routes carry `[AllowAnonymous]` for public endpoints |

> **Scope boundary**: No new DB schema changes. `AuditLog` entity already supports the `UnauthorizedAccessAttempt` action string via the existing `Action` (string) column from `task_003_db_user_schema.md`.

## Implementation Plan

1. **Create `Middleware/RbacAuthorizationHandler.cs`**: implement `IAuthorizationMiddlewareResultHandler`. In `HandleAsync`:
   - Inspect `context.Result` — if `context.Result.Challenged` (no authenticated user / invalid JWT), delegate to the default `JwtBearerEvents.OnChallenge` handler already wired in `Program.cs` (returns HTTP 401). Do NOT duplicate 401 logic here.
   - If `context.Result.Forbidden` (authenticated user, insufficient role): set response status to 403, `Content-Type: application/json; charset=utf-8`, write body `{"error":"Access denied — insufficient role permissions"}`.
   - After writing the 403 body, resolve `IAuditLogService` from `context.HttpContext.RequestServices` and call `LogAsync` with action `"UnauthorizedAccessAttempt"`, `UserId` from `context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value`, `ResourceType = "API"`, `ResourceId = context.HttpContext.Request.Path`, `IpAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString()`.

2. **Register `RbacAuthorizationHandler` in `Program.cs`**: before `builder.Build()`, add:
   ```csharp
   builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, RbacAuthorizationHandler>();
   ```
   Place this registration **after** `builder.Services.AddAuthorization(...)` to override the default handler.

3. **Verify `[Authorize]` coverage on `AuthController`**: confirm that all endpoints requiring authenticated access carry `[Authorize(Policy = "...")]` at controller or action level. The `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh` endpoints that are publicly accessible MUST have `[AllowAnonymous]` — confirm this is in place.

4. **Verify privilege escalation prevention**: ASP.NET Core's `RequireRole(...)` policy is evaluated against the JWT `role` claim using a strict equality check. There is no built-in claim elevation path. Document this in a `// WHY: RequireRole performs exact claim match; no elevation path exists` comment in `Program.cs` adjacent to policy registration.

5. **Verify edge case — no role claim**: when a JWT is valid but carries no `role` claim, `RequireRole` fails. ASP.NET Core returns a 403 Forbidden (authorization challenge). The custom handler intercepts this. Because `User.Identity.IsAuthenticated` is still `true` (valid JWT), the handler writes 403. **Action required**: add a startup-registered fallback authorization policy (`DefaultPolicy`) requiring `User.Identity.IsAuthenticated` only — so requests without any role claim still yield 403 (access denied), not 401:
   ```csharp
   opts.DefaultPolicy = new AuthorizationPolicyBuilder()
       .RequireAuthenticatedUser()
       .Build();
   ```
   This ensures a valid JWT with no role → 403 (not 401). HTTP 401 is only returned when the JWT itself is missing or has an invalid signature (handled by `JwtBearerEvents.OnChallenge`).

   > **Edge case reconciliation**: The US edge case says "no role claim → HTTP 401 (unverified identity)". However, if the JWT is cryptographically valid but lacks a role claim, ASP.NET Core authenticates the user (401 resolved) but fails authorization (403). The test for "no role claim" should be split: (a) no JWT at all → 401 (handled by existing JwtBearerEvents), (b) valid JWT with no role → 403. Document this interpretation in the handler comments.

6. **Add `UnauthorizedAccessAttempt` constant to `AuditLogService`**: define a `public const string UnauthorizedAccessAttempt = "UnauthorizedAccessAttempt"` in `AuditLogService.cs` (alongside existing constants like `LoginSuccess`) for compile-time safety.

7. **Manual integration test**: using a test JWT issued with `Role = "Patient"`, call `GET /api/v1/queue` (Staff-only stub endpoint); assert HTTP 403 with `{"error":"Access denied — insufficient role permissions"}` in response body and a new row in `AuditLogs` table with the correct action and userId.

## Current Project State

```
Server/
  Configuration/
    JwtOptions.cs                              ← Strongly-typed JWT config ✓
  Controllers/
    AuthController.cs                          ← POST /api/v1/auth/{login,refresh,logout} ✓
  Data/
    AppDbContext.cs                            ← EF Core DbContext ✓
    Entities/
      ApplicationUser.cs                       ← IdentityUser extension ✓
      AuditLog.cs                              ← Append-only event entity ✓
  Middleware/
    SecurityHeadersMiddleware.cs               ← HTTPS enforcement, security headers ✓
    RbacAuthorizationHandler.cs               ← [TO CREATE — this task]
  Models/
    Auth/
      LoginRequest.cs                          ← Inbound DTO ✓
      LoginResponse.cs                         ← Outbound DTO ✓
  Services/
    IAuditLogService.cs                        ← Audit log interface ✓
    AuditLogService.cs                         ← Append-only audit log writer ✓
    IAuthService.cs                            ← Auth interface ✓
    AuthService.cs                             ← JWT + refresh token logic ✓
  Program.cs                                   ← DI, Identity, JWT bearer, RBAC policies ✓
  Server.csproj                                ← ASP.NET Core 9 project ✓
  appsettings.json                             ← Jwt section ✓
  appsettings.Development.json                 ← Dev Kestrel config ✓
```

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Server/Middleware/RbacAuthorizationHandler.cs` | Custom `IAuthorizationMiddlewareResultHandler` returning HTTP 403 JSON body and writing `UnauthorizedAccessAttempt` to AuditLog |
| CREATE | `Server/Security/AuthorizationPolicies.cs` | Centralized policy names and supported roles for explicit RBAC policy usage |
| CREATE | `Server/Security/JwtRoleClaimValidator.cs` | Rejects tokens missing a role claim during JWT validation so missing-role requests return 401 |
| MODIFY | `Server/Program.cs` | Register `RbacAuthorizationHandler` as singleton `IAuthorizationMiddlewareResultHandler` replacement; add `DefaultPolicy` requiring `RequireAuthenticatedUser()` |
| MODIFY | `Server/Controllers/AuthController.cs` | Switch protected logout route to explicit known-role policy |
| MODIFY | `Server/Services/AuditLogService.cs` | Add `public const string UnauthorizedAccessAttempt = "UnauthorizedAccessAttempt"` constant alongside existing action constants |
| MODIFY | `Server/Services/IAuditLogService.cs` | Add optional `resourceId` parameter so attempted route can be persisted in AuditLog |
| CREATE | `Server.Tests/Server.Tests.csproj` | Test project for RBAC middleware and JWT role-claim validation |
| CREATE | `Server.Tests/Middleware/RbacAuthorizationHandlerTests.cs` | Unit tests for 403 payload, audit log writes, and challenge delegation |
| CREATE | `Server.Tests/Security/JwtRoleClaimValidatorTests.cs` | Unit tests covering missing-role JWT rejection |

## External References

- [ASP.NET Core 9 — Custom Authorization Failure Handling (`IAuthorizationMiddlewareResultHandler`)](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/customizingauthorizationmiddlewareresponse?view=aspnetcore-9.0)
- [ASP.NET Core 9 — Policy-based Authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-9.0)
- [ASP.NET Core 9 — JWT Bearer Authentication (`JwtBearerEvents`)](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn?view=aspnetcore-9.0)
- [OWASP — Broken Access Control (A01:2021)](https://owasp.org/Top10/A01_2021-Broken_Access_Control/)
- [OWASP — JWT Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/JSON_Web_Token_for_Java_Cheat_Sheet.html)
- [NFR-005 — RBAC mutual exclusivity](`.propel/context/docs/design.md`)
- [TR-001 — ASP.NET Core 9 policy-based authorization middleware](`.propel/context/docs/design.md`)

## Build Commands

```bash
# Build backend
cd Server
dotnet build Server.csproj

# Run Server (verify 403 responses manually via curl or Swagger UI)
dotnet run --project Server.csproj

# Verify AuditLog writes (after login + unauthorized call)
# SELECT * FROM "AuditLogs" WHERE "Action" = 'UnauthorizedAccessAttempt' ORDER BY "Timestamp" DESC LIMIT 5;
```

## Implementation Validation Strategy

- [x] Unit tests pass (`dotnet test .\\Server.Tests\\Server.Tests.csproj --no-restore` with `DOTNET_ROLL_FORWARD=Major`)
- [ ] Integration tests pass — authenticated Patient JWT receives HTTP 403 on Staff-only route
- [ ] Integration tests pass — authenticated Staff JWT receives HTTP 403 on Admin-only route
- [x] Missing-role JWTs are rejected during token validation and challenge as HTTP 401
- [ ] Integration tests pass — invalid JWT signature receives HTTP 401 (not 403)
- [x] AuditLog write path now persists `ResourceId` (attempted route path)
- [x] RBAC handler returns exact 403 body `{"error":"Access denied — insufficient role permissions"}` in unit tests
- [x] `[AllowAnonymous]` confirmed on public auth endpoints (`POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`)

## Implementation Checklist

- [x] Create `Server/Middleware/RbacAuthorizationHandler.cs` implementing `IAuthorizationMiddlewareResultHandler` with 403 JSON body and audit log write
- [x] Add `public const string UnauthorizedAccessAttempt = "UnauthorizedAccessAttempt"` to `AuditLogService.cs`
- [x] Register `RbacAuthorizationHandler` as singleton in `Program.cs` after `AddAuthorization(...)`
- [x] Replace the planned default-policy fallback with JWT role-claim validation so missing-role tokens fail authentication with HTTP 401
- [x] Add `// WHY: RequireRole performs exact claim match; no elevation path exists` comment adjacent to policy registration in `Program.cs`
- [x] Verify `[AllowAnonymous]` is applied to all public-facing auth endpoints in `AuthController.cs`
- [x] Add unit tests covering 403 response body, audit log write, challenge delegation, and missing-role JWT rejection
- [x] Generate evaluation metrics report
