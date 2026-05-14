# Bug Fix Task - [BUG_login-signin-error]

## Bug Report Reference
- Bug ID: bug_login-signin-error
- Source: User issue description - "Unable to sign in right now. Please try again."

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Core authentication workflow blocked from UI
- **Affected Version**: Current local workspace state on 2026-05-13
- **Environment**: Windows, Vite dev server on http://localhost:5173, ASP.NET Core API local profile

### Steps to Reproduce
1. Start frontend Vite dev server and backend API in local development profile.
2. Open login page and submit valid credentials.
3. **Expected**: Successful authentication and role-based redirect.
4. **Actual**: UI shows "Unable to sign in right now. Please try again."

**Error Output**:
```text
Frontend symptom: "Unable to sign in right now. Please try again."
Proxy-level behavior: /api requests targeted https://localhost:7185 while API was active on http://localhost:5194.
```

### Root Cause Analysis
- **File**: `app/vite.config.ts:9`
- **Component**: Vite dev server proxy
- **Function**: `/api` proxy routing
- **Cause**:
  - Immediate trigger: frontend login request proxied to `https://localhost:7185`, which was unavailable.
  - Underlying cause: hardcoded proxy target mismatched current backend listening endpoint (`http://localhost:5194`).
  - Why not caught earlier: no automated proxy connectivity check in local startup validation.

### Impact Assessment
- **Affected Features**: Login, registration follow-up flows, all frontend API-backed screens
- **User Impact**: Users cannot authenticate reliably from UI despite valid credentials
- **Data Integrity Risk**: No
- **Security Implications**: Medium (temporary debug auth endpoint introduced during investigation was removed)

## Fix Overview
Align frontend `/api` proxy with active local backend endpoint and remove temporary auth controller debug modifications created during troubleshooting.

**Fix Components**

| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Update Vite proxy target to active API endpoint | Code change | Restores frontend-to-backend connectivity for auth calls |
| Remove temporary debug endpoint in auth controller | Code change | Eliminates unintended security surface and returns controller to intended behavior |
| Validate login through proxied route | Test/validation | Confirms user-facing issue is actually fixed |

## Fix Dependencies
- Backend API running in local profile (`http://localhost:5194`)
- Frontend Vite server restart after config update

## Impacted Components
### Frontend Configuration
- Updated: `app/vite.config.ts`

### Backend API Controller
- Updated: `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs`

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/vite.config.ts` | Change `/api` proxy target from unavailable HTTPS endpoint to active local HTTP endpoint |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Remove temporary dev password endpoint and restore original constructor dependencies |
| DELETE | `Program.cs` | Remove accidental root-level scratch file from troubleshooting |
| DELETE | `HashPassword.cs` | Remove accidental root-level scratch file from troubleshooting |
| DELETE | `HashGen.csproj` | Remove accidental root-level scratch file from troubleshooting |
| DELETE | `check_passwords.sql` | Remove accidental root-level scratch file from troubleshooting |
| DELETE | `obj/HashGen.csproj.nuget.dgspec.json` | Remove accidental generated restore artifact |
| DELETE | `obj/HashGen.csproj.nuget.g.props` | Remove accidental generated restore artifact |
| DELETE | `obj/HashGen.csproj.nuget.g.targets` | Remove accidental generated restore artifact |
| DELETE | `obj/project.assets.json` | Remove accidental generated restore artifact |
| DELETE | `obj/project.nuget.cache` | Remove accidental generated restore artifact |

> Only list concrete, verifiable file operations. No speculative directory trees.

## Implementation Plan
- Identify actual backend listening endpoint from runtime logs.
- Reproduce auth success directly on backend endpoint to confirm backend health.
- Update Vite `/api` proxy target to active endpoint.
- Remove temporary debugging endpoint from auth controller.
- Restart frontend server to apply new Vite config.
- Validate `/api/v1/auth/login` via frontend proxy path.

## Regression Prevention Strategy
- [ ] Unit test for frontend environment config resolution (if multiple local profiles are expected)
- [ ] Integration test for login flow through frontend `/api` proxy
- [ ] Edge case test for backend profile changes (HTTP-only vs HTTPS-enabled startup)

## Rollback Procedure
1. Revert `app/vite.config.ts` proxy target to previous value if backend returns to HTTPS-only profile.
2. Restart Vite server and validate login route response code and token payload.

## External References
- Vite proxy configuration docs (for `server.proxy` behavior)

## Build Commands
- Backend build: `cd src/PropelIQ.Api; "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" build -c Debug`
- Backend run: `cd src/PropelIQ.Api; "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" run --no-build`
- Frontend run: `cd app; npm.cmd run dev`
- Proxy validation: `Invoke-RestMethod -Uri "http://localhost:5173/api/v1/auth/login" -Method Post -ContentType "application/json" -Body '{"email":"admin@propeliq.dev","password":"Admin@12345!"}'`

## Implementation Validation Strategy
- [x] Bug no longer reproducible (proxied login returns token payload)
- [ ] All existing tests pass (not fully executed in this task)
- [ ] New regression tests pass (not yet added)

## Implementation Checklist
- [x] Reproduced issue path and confirmed endpoint mismatch
- [x] Applied minimal proxy fix
- [x] Removed temporary debug endpoint from auth controller
- [x] Removed accidental scratch artifacts
- [x] Validated login through frontend proxy path
