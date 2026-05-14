# Bug Fix Task - bug_auth_401_swagger

## Bug Report Reference
- **Bug ID**: bug_auth_401_swagger
- **Source**: Developer report – POST `http://localhost:5194/api/v1/auth/login` returns 401 Unauthorized

---

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Core developer workflow broken – Swagger UI cannot be used to call any authenticated endpoint
- **Affected Version**: Current HEAD (Development environment)
- **Environment**: Windows, ASP.NET Core 8, Swagger UI (Swashbuckle 6.x), Chrome/Edge browser

### Steps to Reproduce
1. Start backend: `dotnet run` in `src/PropelIQ.Api/`
2. Navigate to `http://localhost:5194/swagger/index.html`
3. **Observe**: Swagger UI is stuck on "loading" – inline style CSP violations in browser console
4. Even if partially loaded: Swagger has no "Authorize" button to add a Bearer token
5. Call `POST /api/v1/auth/login` via Swagger → may succeed (endpoint is `[AllowAnonymous]`)
6. Copy `accessToken` from response
7. Attempt to call any protected endpoint (e.g., `GET /api/v1/patients`) → **401 Unauthorized**
8. No mechanism in Swagger UI to attach the Bearer token

**Expected**: Swagger UI loads fully; after login, user can paste JWT into the Authorize dialog and call protected endpoints successfully.

**Actual**: Swagger UI blocked by CSP (stuck loading); even when partially functional, there is no Bearer token input – all protected endpoints return 401.

**Error Output**:
```text
Browser console:
[error] Applying inline style violates the following Content Security Policy directive
        'default-src 'self''. Note that 'style-src' was not explicitly set...

API response for protected endpoints:
HTTP 401 Unauthorized
{ "error": "Unauthorized.", "code": "UNAUTHORIZED" }
```

**Verification**: Direct PowerShell call to login endpoint returns 200 + tokens – confirming the endpoint itself is NOT broken.

---

### Root Cause Analysis

#### Root Cause 1 (PRIMARY) – Missing JWT Bearer Security Definition in SwaggerGen

- **File**: `src/PropelIQ.Api/Program.cs` lines ~140–148
- **Component**: Swagger / OpenAPI configuration
- **Function**: `AddSwaggerGen` registration
- **Cause**: `AddSwaggerGen` only registers `SwaggerDoc` with title/version info. There is no `AddSecurityDefinition("Bearer", ...)` or `AddSecurityRequirement(...)` call. As a result, Swagger UI renders no "Authorize" button and cannot attach `Authorization: Bearer <token>` headers to requests. Every call to a JWT-protected endpoint from Swagger returns 401.

#### Root Cause 2 (SECONDARY) – Dev CSP Too Strict for Swagger UI

- **File**: `src/PropelIQ.Api/appsettings.Development.json` → `SecurityHeaders.ContentSecurityPolicy`
- **Component**: `SecurityHeadersMiddleware`
- **Function**: `InvokeAsync` – `Content-Security-Policy` header appended to all responses
- **Cause**: The CSP `"default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'"` blocks:
  - Inline styles needed by Swagger UI (`style-src 'unsafe-inline'` missing)
  - `data:` URI images used by Swagger UI SVG icons (`img-src data:` missing)
  
  `SecurityHeadersMiddleware` applies this CSP to **all** responses including `/swagger/*`, causing Swagger UI to fail rendering in the browser.

---

### Impact Assessment
- **Affected Features**: Swagger UI (developer tooling), all JWT-protected API endpoints when accessed via Swagger
- **User Impact**: Developers cannot use Swagger to test authenticated endpoints; hampers local development workflow
- **Data Integrity Risk**: No
- **Security Implications**: Fixes are Development-only. Production CSP remains strict. Adding `AddSecurityDefinition` to SwaggerGen does not weaken production security.

---

## Fix Overview

Two targeted changes fix both root causes:

1. **`Program.cs`** – Add `AddSecurityDefinition("Bearer", ...)` and `AddSecurityRequirement(...)` to `AddSwaggerGen` so Swagger UI displays the Authorize button and attaches JWT Bearer tokens to requests.
2. **`appsettings.Development.json`** – Extend the Development-only CSP to permit `style-src 'unsafe-inline'` and `img-src data:` so Swagger UI can render inline styles and SVG icons.

---

## Fix Dependencies
- None (both changes are self-contained; no package additions required)

---

## Impacted Components

### ASP.NET Core API
- `src/PropelIQ.Api/Program.cs` – Modified: `AddSwaggerGen` block
- `src/PropelIQ.Api/appsettings.Development.json` – Modified: `SecurityHeaders.ContentSecurityPolicy` value

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/Program.cs` | Add `AddSecurityDefinition` + `AddSecurityRequirement` inside `AddSwaggerGen` |
| MODIFY | `src/PropelIQ.Api/appsettings.Development.json` | Relax CSP `style-src` and `img-src` for Swagger UI in Development |

---

## Implementation Plan

### Step 1 – Add JWT Bearer Security to SwaggerGen (`Program.cs`)

Locate `builder.Services.AddSwaggerGen(c => { ... })` (lines ~140–148) and add after the `SwaggerDoc` call:

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "PropelIQ API",
        Version = "v1",
        Description = "Backend API for PropelIQ platform"
    });

    // JWT Bearer auth for Swagger UI
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT access token (without the 'Bearer' prefix).",
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer",
                },
            },
            Array.Empty<string>()
        }
    });
});
```

### Step 2 – Relax Development CSP (`appsettings.Development.json`)

Change the `ContentSecurityPolicy` value from:
```
"default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'"
```
To:
```
"default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; object-src 'none'; base-uri 'self'; frame-ancestors 'none'"
```

This only affects Development. Production `appsettings.Production.json` must retain the strict CSP unchanged.

---

## Regression Prevention Strategy

- [x] Manual test: Swagger UI loads fully with no CSP console errors
- [x] Manual test: "Authorize" button is visible in Swagger UI
- [x] Manual test: POST `/api/v1/auth/login` → copy token → click Authorize → paste token → call `GET /api/v1/health` → 200 OK
- [x] Manual test: Call protected endpoint without token → still returns 401 (security not regressed)
- [x] Verify `appsettings.Production.json` CSP is unchanged

---

## Rollback Procedure

1. Revert `Program.cs` `AddSwaggerGen` block to remove the `AddSecurityDefinition`/`AddSecurityRequirement` calls
2. Revert `appsettings.Development.json` `ContentSecurityPolicy` to original value
3. Restart `dotnet run` to pick up config change

---

## External References
- [Swashbuckle JWT Bearer Configuration](https://github.com/domaindrivendev/Swashbuckle.AspNetCore#add-security-definitions-and-requirements)
- [MDN: Content Security Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/CSP)

---

## Build Commands

```powershell
cd src/PropelIQ.Api
dotnet run
# Navigate to http://localhost:5194/swagger/index.html
```

---

## Implementation Validation Strategy

- [x] Swagger UI loads without CSP console errors
- [x] Authorize button present in Swagger UI
- [x] Login → token → Authorize → protected endpoint call succeeds
- [x] Direct API calls (PowerShell/Postman) continue to work unchanged
- [x] No changes to production security configuration

## Implementation Checklist

- [x] Add `AddSecurityDefinition("Bearer", ...)` in `AddSwaggerGen` block in `Program.cs`
- [x] Add `AddSecurityRequirement(...)` in `AddSwaggerGen` block in `Program.cs`
- [x] Update `ContentSecurityPolicy` in `appsettings.Development.json` to allow `style-src 'unsafe-inline'` and `img-src data:`
- [x] Verify `appsettings.Production.json` CSP unchanged
- [x] Restart server and manually validate Swagger UI in browser
