# Task - task_002_be_ci_route_authorization_gate

## Requirement Reference

- User Story: [US_002](.propel/context/tasks/EP-001/us_002/us_002.md)
- Story Location: `.propel/context/tasks/EP-001/us_002/us_002.md`
- Acceptance Criteria:
  - AC-4: Given a new route is added to any bounded module, when the route does not carry an explicit `[Authorize]` decorator, the CI gate MUST fail with error `"Unauthenticated route detected: [route]"`, ensuring no endpoint is accidentally left open.
- Edge Cases:
  - Intentionally public endpoints (e.g., `POST /api/v1/auth/login`) must carry `[AllowAnonymous]` to be excluded from the gate failure — no implicit allow list.
  - Health check endpoints (`/health`, `/healthz`) are framework-registered and not controller-based; they are excluded from the reflection scan by design.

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
| Test Framework | xUnit | 2.9.x |
| Reflection API | .NET Reflection | .NET 9 |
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

Creates an xUnit test project (`Server.Tests`) with a `RouteAuthorizationAuditTests` test class. Using .NET reflection, the test loads the `ClinIQ.Server` assembly, discovers all `ControllerBase` subclasses, enumerates every public action method, and asserts that each action (and its controller class) carries either an `[Authorize]` or `[AllowAnonymous]` attribute. Any action missing both attributes causes the test to fail with a human-readable message: `"Unauthenticated route detected: [ControllerName].[ActionName]"`. This test runs as a standard CI gate — if it fails, the build pipeline blocks the PR merge, ensuring no endpoint is accidentally left open as bounded modules grow.

## Dependent Tasks

- `EP-001/us_001/task_002_be_auth_api.md` — The `ClinIQ.Server` assembly must be buildable and all existing controllers must carry the expected `[Authorize]` / `[AllowAnonymous]` decorators before this test can pass on green.
- `EP-001/us_002/task_001_be_rbac_authorization_handler.md` — The RBAC enforcement task should be implemented first so the test suite reflects the final decorator state of all controllers.

## Impacted Components

| Component | Action | Notes |
|-----------|--------|-------|
| `Server.Tests/Server.Tests.csproj` | MODIFY | Reuse the existing xUnit test project created by task_001 |
| `Server.Tests/RouteAuthorizationAuditTests.cs` | CREATE | Reflection-based controller action scan asserting `[Authorize]` or `[AllowAnonymous]` on every action |
| `README.md` | MODIFY | Document the CI gate and the explicit authorization requirement for controller actions |
| `.github/workflows/server-tests.yml` | CREATE | Pull request gate that runs the route authorization audit tests on every PR to `main` |

## Implementation Plan

1. **Create test project** (`Server.Tests/Server.Tests.csproj`): add a new xUnit test project targeting `net9.0`. Reference the main `Server.csproj` project. Add NuGet packages: `xunit 2.9.x`, `xunit.runner.visualstudio 2.8.x`, `Microsoft.NET.Test.Sdk`. Do NOT add `WebApplicationFactory` or `Microsoft.AspNetCore.Mvc.Testing` — this test uses only reflection, no HTTP requests.

2. **Create `RouteAuthorizationAuditTests.cs`**: add a single `[Fact]` test `AllControllerActionsMustBeAuthorized`.

3. **Reflection scan logic inside the test**:
   - Load the assembly: `Assembly.Load("Server")` (or use `typeof(AuthController).Assembly` for a direct reference that avoids string-based assembly loading).
   - Discover controller types: filter types where `typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract`.
   - For each controller type, enumerate public instance methods that are not inherited from `ControllerBase` itself (filter: `method.DeclaringType != typeof(ControllerBase)` and `method.IsPublic`).
   - For each action method, check:
     - Method has `[Authorize]` attribute, **OR**
     - Method has `[AllowAnonymous]` attribute, **OR**
     - Controller class has `[Authorize]` attribute (covers all actions on the controller), **OR**
     - Controller class has `[AllowAnonymous]` attribute (intentional public controller).
   - If none of the above: add to `violatingRoutes` list: `$"{controller.Name}.{method.Name}"`.

4. **Assertion**: after scanning all types, assert `violatingRoutes` is empty:
   ```csharp
   Assert.True(
       violatingRoutes.Count == 0,
       "Unauthenticated route detected: " + string.Join(", ", violatingRoutes)
   );
   ```

5. **Exclude non-action methods**: methods decorated with `[NonAction]` must be excluded from the scan. Add filter: `method.GetCustomAttribute<NonActionAttribute>() == null`.

6. **Document the gate in `README.md` or `CONTRIBUTING.md`**: add a note explaining that all new controller actions must carry `[Authorize(Policy = "...")]` or `[AllowAnonymous]` — the CI gate (`RouteAuthorizationAuditTests`) will block PRs that violate this rule.

## Current Project State

```
Server/
  Controllers/
    AuthController.cs                          ← [Authorize] / [AllowAnonymous] present ✓
  Program.cs                                   ← RBAC policies registered ✓
  Server.csproj                                ← ASP.NET Core 9 project ✓

Server.Tests/                                  ← [TO CREATE — this task]
  Server.Tests.csproj
  RouteAuthorizationAuditTests.cs
```

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `Server.Tests/RouteAuthorizationAuditTests.cs` | Reflection-based test asserting every controller action has `[Authorize]` or `[AllowAnonymous]` |
| MODIFY | `README.md` | Add a backend CI gate note and local command for the route authorization audit test |
| CREATE | `.github/workflows/server-tests.yml` | Add a GitHub Actions PR gate that runs the route authorization audit tests |

## External References

- [xUnit 2.9 — Getting Started with .NET Core](https://xunit.net/docs/getting-started/netcore/cmdline)
- [.NET 9 — System.Reflection — Assembly / MethodInfo / CustomAttributeExtensions](https://learn.microsoft.com/en-us/dotnet/api/system.reflection?view=net-9.0)
- [ASP.NET Core 9 — `[Authorize]` and `[AllowAnonymous]` attributes](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/simple?view=aspnetcore-9.0)
- [OWASP — A01:2021 Broken Access Control — Misconfigured Route Protection](https://owasp.org/Top10/A01_2021-Broken_Access_Control/)
- [NFR-005 — RBAC mutual exclusivity](`.propel/context/docs/design.md`)
- [AC-4 — CI gate requirement](`.propel/context/tasks/EP-001/us_002/us_002.md`)

## Build Commands

```bash
# Create test project
cd Server.Tests
dotnet new xunit -n Server.Tests --framework net9.0

# Add project reference to main server
dotnet add Server.Tests/Server.Tests.csproj reference Server/Server.csproj

# Run CI gate test
dotnet test Server.Tests/Server.Tests.csproj --filter "FullyQualifiedName~RouteAuthorizationAuditTests" --logger "console;verbosity=detailed"

# Expected pass output:
# Passed: AllControllerActionsMustBeAuthorized

# Expected failure output (missing [Authorize] on new route):
# Failed: AllControllerActionsMustBeAuthorized
# Unauthenticated route detected: NewFeatureController.GetUnsecuredData
```

## Implementation Validation Strategy

- [x] Unit tests pass — `$env:DOTNET_ROLL_FORWARD='Major'; dotnet test .\Server.Tests\Server.Tests.csproj --no-restore --filter "FullyQualifiedName~RouteAuthorizationAuditTests"` succeeded with 3 passing tests
- [x] Negative proof added — synthetic undecorated controller action is detected as `FakeUndecoratedController.GetUnsecuredData`
- [x] Confirm `[AllowAnonymous]` on `POST /api/v1/auth/login` and `POST /api/v1/auth/refresh` actions does not trigger failure
- [x] Confirm `[NonAction]` helper methods on controllers are excluded from the scan
- [x] CI pipeline executes `dotnet test` on the `Server.Tests` project as part of the PR build gate via `.github/workflows/server-tests.yml`

## Implementation Checklist

- [x] Reuse the existing `Server.Tests/Server.Tests.csproj` xUnit project targeting `net9.0`
- [x] Create `Server.Tests/RouteAuthorizationAuditTests.cs` with `AllControllerActionsMustBeAuthorized` fact test
- [x] Implement reflection scan: load assembly via `typeof(AuthController).Assembly`, discover all non-abstract `ControllerBase` subclasses
- [x] Filter each public action method for `[Authorize]` or `[AllowAnonymous]` on method or declaring class; exclude `[NonAction]` methods
- [x] Collect violating routes and assert empty with failure message `"Unauthenticated route detected: [routes]"`
- [x] Add negative proof confirming the gate fails correctly on a mock undecorated action
- [x] Add CI gate documentation note to `README.md`
- [x] Add a GitHub Actions workflow that runs `dotnet test` for `RouteAuthorizationAuditTests` on pull requests to `main`
- [x] Generate evaluation metrics report
