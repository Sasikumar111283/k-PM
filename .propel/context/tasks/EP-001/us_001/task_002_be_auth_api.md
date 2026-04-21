# Task - task_002_be_auth_api

## Requirement Reference

- **User Story**: US_001
- **Story Location**: .propel/context/tasks/EP-001/us_001/us_001.md
- **Acceptance Criteria**:
  - AC-1: `POST /api/v1/auth/login` authenticates credentials, issues JWT access token (15-min expiry), sets rotating HttpOnly refresh token cookie, returns role-appropriate redirect target.
  - AC-2: Invalid email or password → HTTP 401 with generic "Invalid email or password" message; no field-level disclosure.
  - AC-3: Within 60s of access token expiry, any authenticated request triggers silent token refresh via `POST /api/v1/auth/refresh`; new access token and new refresh token issued.
- **Edge Cases**:
  - `isActive = false` → HTTP 401 "Your account has been deactivated. Contact your administrator." No token issued.
  - Malformed JWT in Authorization header → HTTP 401; log `InvalidTokenAttempt` to `AuditLog` with action type, user agent, IP address.
  - TLS not available → all HTTP requests redirected to HTTPS; plaintext connections refused (NFR-003).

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
| Frontend | N/A (consumed by `task_001`) | — |
| Backend | ASP.NET Core | 9.0 |
| Database | PostgreSQL | 16 |
| Auth | ASP.NET Core Identity + JWT (refresh token rotation) | — |
| Cache | Redis (Upstash free tier) | 7.x |
| Library | Microsoft.AspNetCore.Authentication.JwtBearer | 9.x |
| Library | Microsoft.AspNetCore.Identity | 9.x |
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

Implement the server-side authentication API for US_001 using ASP.NET Core 9 with ASP.NET Core Identity and JWT bearer authentication. This task covers: the `POST /api/v1/auth/login` endpoint (credential validation, JWT issuance, HttpOnly refresh cookie), the `POST /api/v1/auth/refresh` endpoint (rotating refresh token), policy-based RBAC middleware enforcing Patient/Staff/Admin mutually exclusive permissions, audit logging of security events, and HTTPS enforcement. All API responses must never disclose internal error details to the client.

---

## Dependent Tasks

- **task_003_db_user_schema.md** — `User` entity, `AuditLog` entity, and EF Core migrations must be applied before this task's integration tests can run.

---

## Impacted Components

| Component | Action | Notes |
|-----------|--------|-------|
| `Controllers/AuthController.cs` | CREATE | `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout` |
| `Services/AuthService.cs` | CREATE | Business logic: credential validation, token generation, refresh rotation |
| `Services/IAuthService.cs` | CREATE | Interface for DI |
| `Services/AuditLogService.cs` | CREATE | Append-only audit log writer for security events |
| `Services/IAuditLogService.cs` | CREATE | Interface for DI |
| `Models/Auth/LoginRequest.cs` | CREATE | `[Required] Email`, `[Required] Password` DTO with data annotations |
| `Models/Auth/LoginResponse.cs` | CREATE | `AccessToken`, `Role`, `ExpiresIn` DTO |
| `Configuration/JwtOptions.cs` | CREATE | Strongly-typed options: Secret, Issuer, Audience, AccessTokenExpiryMinutes (15) |
| `Middleware/SecurityHeadersMiddleware.cs` | CREATE | HTTPS redirect enforcement, HSTS headers (NFR-003) |
| `Program.cs` | MODIFY | Register Identity, JWT auth, RBAC policies, DI services, HTTPS redirection |

---

## Implementation Plan

1. **Configure JWT options** (`Configuration/JwtOptions.cs`, `appsettings.json`): bind `Jwt:Secret` (min 32-byte key from environment variable — never hardcoded), `Issuer`, `Audience`, `AccessTokenExpiryMinutes = 15`, `RefreshTokenExpiryDays = 7`.

2. **Register services** (`Program.cs`):
   - Add ASP.NET Core Identity with `IdentityUser` (custom `ApplicationUser` extending from `task_003`).
   - Configure `AddAuthentication().AddJwtBearer()` with token validation parameters (ValidateIssuer, ValidateAudience, ValidateLifetime, ValidateIssuerSigningKey).
   - Register three RBAC authorization policies: `"PatientOnly"`, `"StaffOnly"`, `"AdminOnly"` using `policy.RequireRole(...)`.
   - Register `IAuthService`, `IAuditLogService` as scoped.
   - Add `app.UseHttpsRedirection()` and `app.UseHsts()` before all middleware.

3. **Implement `POST /api/v1/auth/login`** (`AuthController.cs` + `AuthService.cs`):
   - Validate `LoginRequest` model state; return HTTP 400 on invalid model.
   - Find user by email via `UserManager<ApplicationUser>`; if not found → return HTTP 401 with generic "Invalid email or password" (no email-existence disclosure).
   - Check `isActive`; if false → return HTTP 401 "Your account has been deactivated. Contact your administrator."
   - Verify password hash via `UserManager.CheckPasswordAsync`; if invalid → return HTTP 401 generic message.
   - On success: generate signed JWT (HS256, 15-min expiry, `role` claim, `sub` = userId).
   - Generate cryptographically secure refresh token (`RandomNumberGenerator.GetBytes(64)`, Base64-encoded); store hash in `User.RefreshTokenHash`, set `User.RefreshTokenExpiresAt = UtcNow + 7 days`.
   - Set `HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth/refresh` cookie with refresh token.
   - Return `LoginResponse` with access token, role, expiry.

4. **Implement `POST /api/v1/auth/refresh`** (`AuthController.cs` + `AuthService.cs`):
   - Read refresh token from HttpOnly cookie.
   - Look up user by hashed refresh token; validate not expired.
   - Rotate: generate new refresh token, invalidate old one (store new hash, update expiry).
   - Issue new JWT access token; set new HttpOnly cookie.
   - Return new `LoginResponse`.

5. **Implement `POST /api/v1/auth/logout`** (`AuthController.cs`):
   - Clear refresh token cookie (set expired cookie with same attributes).
   - Null out `User.RefreshTokenHash` in DB.
   - Log `Logout` action to AuditLog.

6. **RBAC middleware** (`Program.cs`): configure `[Authorize(Policy = "PatientOnly")]`, `[Authorize(Policy = "StaffOnly")]`, `[Authorize(Policy = "AdminOnly")]` attribute usage patterns; document enforcement in `AuthController` and future controllers.

7. **Security audit logging** (`AuditLogService.cs`): write append-only `AuditLog` row for `LoginSuccess`, `LoginFailure`, `InvalidTokenAttempt`, `Logout` events. Include: `userId` (nullable), `action`, `resourceType = "Auth"`, `ipAddress`, `userAgent`, `timestamp = UtcNow`.

8. **Malformed JWT handling**: register a custom `JwtBearerEvents.OnChallenge` handler that, when `AuthenticateResult` fails due to a malformed/invalid token, logs `InvalidTokenAttempt` to AuditLog and returns HTTP 401 with a sanitized body (no stack trace, no token detail).

---

## Current Project State

```
Server/                                       ← ASP.NET Core 9 backend project root
  Configuration/
    JwtOptions.cs                             ← Strongly-typed JWT config (env var) ✓
  Controllers/
    AuthController.cs                         ← POST /api/v1/auth/{login,refresh,logout} ✓
  Data/
    Entities/
      ApplicationUser.cs                      ← IdentityUser extension (stub, task_003 completes) ✓
      AuditLog.cs                             ← Append-only event entity (stub, task_003 completes) ✓
    AppDbContext.cs                           ← EF Core DbContext stub (task_003 adds migrations) ✓
  Middleware/
    SecurityHeadersMiddleware.cs              ← Security headers + HTTPS enforcement ✓
  Models/
    Auth/
      LoginRequest.cs                         ← Inbound DTO with [Required] annotations ✓
      LoginResponse.cs                        ← Outbound DTO: AccessToken, Role, ExpiresIn ✓
  Services/
    IAuditLogService.cs                       ← Append-only audit log interface ✓
    AuditLogService.cs                        ← EF Core INSERT-only implementation ✓
    IAuthService.cs                           ← Auth operations interface + AuthResult ✓
    AuthService.cs                            ← JWT + refresh token rotation logic ✓
  Program.cs                                  ← DI, Identity, JWT bearer, RBAC policies ✓
  Server.csproj                               ← ASP.NET Core 9 project file ✓
  appsettings.json                            ← Jwt section (no secrets) ✓
  appsettings.Development.json               ← Dev Kestrel ports ✓
```

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Server/Controllers/AuthController.cs` | REST endpoints: login, refresh, logout under `/api/v1/auth/` |
| CREATE | `Server/Services/IAuthService.cs` | Interface defining auth operations |
| CREATE | `Server/Services/AuthService.cs` | JWT generation, refresh rotation, credential validation |
| CREATE | `Server/Services/IAuditLogService.cs` | Interface for audit log writes |
| CREATE | `Server/Services/AuditLogService.cs` | Append-only audit log writer |
| CREATE | `Server/Models/Auth/LoginRequest.cs` | DTO: Email, Password with `[Required]` |
| CREATE | `Server/Models/Auth/LoginResponse.cs` | DTO: AccessToken, Role, ExpiresIn |
| CREATE | `Server/Configuration/JwtOptions.cs` | Strongly-typed JWT config binding |
| CREATE | `Server/Middleware/SecurityHeadersMiddleware.cs` | HTTPS enforcement, HSTS |
| MODIFY | `Server/Program.cs` | Register Identity, JWT bearer, RBAC policies, DI, HTTPS redirect |
| MODIFY | `Server/appsettings.json` | Add `Jwt` config section (keys read from env at runtime) |

---

## External References

- [ASP.NET Core 9 — JWT Bearer Authentication](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn)
- [ASP.NET Core Identity — Password Hashing](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)
- [ASP.NET Core 9 — Policy-based Authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies)
- [ASP.NET Core — Data Protection (Refresh Token storage)](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/introduction)
- [OWASP Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- [OWASP Session Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html)
- [design.md — NFR-005, NFR-006, TR-001, TR-002, TR-006](.propel/context/docs/design.md)

---

## Build Commands

```bash
# Restore packages
dotnet restore

# Build
dotnet build

# Run tests
dotnet test

# Run with hot reload (dev)
dotnet watch run --project Server/Server.csproj

# Apply migrations (depends on task_003)
dotnet ef database update --project Server/Server.csproj
```

---

## Implementation Validation Strategy

- [ ] Unit tests pass (`AuthService` — login success, login invalid creds, inactive user, token generation)
- [ ] Integration tests pass (`POST /api/v1/auth/login` returns 200 + cookie on valid credentials)
- [ ] Integration tests pass (`POST /api/v1/auth/login` returns 401 generic message on bad credentials)
- [ ] Integration tests pass (`POST /api/v1/auth/refresh` rotates refresh token and issues new access token)
- [ ] Security: no raw exception messages or stack traces in 401/400 responses
- [ ] Security: refresh token cookie has `HttpOnly; Secure; SameSite=Strict`
- [ ] Security: JWT Secret loaded from environment variable only (never from appsettings.json plaintext)
- [ ] Security: `InvalidTokenAttempt` audit log entry written for malformed JWT attempts
- [ ] HTTPS redirect active in all non-development environments
- [ ] RBAC: `[Authorize(Policy = "PatientOnly")]` endpoint returns 403 for Staff/Admin roles

---

## Implementation Checklist

- [x] Create `JwtOptions.cs` and bind from environment variable (not hardcoded)
- [x] Modify `Program.cs`: register Identity, JWT bearer, RBAC policies, HTTPS redirection
- [x] Create `LoginRequest.cs` and `LoginResponse.cs` DTOs
- [x] Create `IAuthService.cs` and `AuthService.cs` with login, refresh, logout logic
- [x] Implement `POST /api/v1/auth/login` with generic 401 on any credential failure
- [x] Implement deactivated-account check (`isActive = false`) returning descriptive 401
- [x] Implement `POST /api/v1/auth/refresh` with refresh token rotation and new HttpOnly cookie
- [x] Implement `POST /api/v1/auth/logout` clearing cookie and nulling refresh token in DB
- [x] Create `IAuditLogService.cs` and `AuditLogService.cs`; write security events
- [x] Register `JwtBearerEvents.OnChallenge` to log `InvalidTokenAttempt` and return sanitized 401
- [x] Create `SecurityHeadersMiddleware.cs` and register HTTPS redirect + HSTS
