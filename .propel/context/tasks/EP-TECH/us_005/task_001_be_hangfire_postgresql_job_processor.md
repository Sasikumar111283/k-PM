---
title: "Task 001 – Hangfire 1.8+ PostgreSQL-Backed Background Job Processor"
task_id: "task_001"
story_id: "us_005"
epic: "EP-TECH"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_005 — Hangfire + EF Core Migrations + Zero-Downtime Pipeline
- **Story Location:** .propel/context/tasks/EP-TECH/us_005/us_005.md
- **Acceptance Criteria:**
  - AC-2: Hangfire initialized with the PostgreSQL storage provider → test background job ("ping" no-op) enqueued → executes within 30 seconds and is visible in the Hangfire dashboard at `/hangfire`.
  - AC-4: Application deployed while background jobs are in-flight → new version starts → in-flight Hangfire jobs complete normally or are retried on the new version without data corruption.
- **Edge Cases:**
  - Hangfire's PostgreSQL schema migrations conflict with existing application schema → Hangfire applies its own schema prefix (`hangfire`); no conflict with application tables; documented in dev setup guide.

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
| Background Jobs | Hangfire Community | 1.8+ |
| Hangfire Storage | Hangfire.PostgreSql | 1.20+ |
| Database | PostgreSQL | 16 |
| Logging | Serilog | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> `Hangfire.PostgreSql` 1.20+ is the locked storage provider for PostgreSQL 16. It creates its schema in a separate `hangfire` PostgreSQL schema prefix, preventing name collisions with EF Core-managed application tables. Hangfire Community Edition is the free tier — no licence key required. The Hangfire dashboard (`/hangfire`) is restricted to Admin-role authenticated users in `Program.cs` authorization filter.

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
Initialize Hangfire 1.8+ with PostgreSQL as the durable backing store (TR-010) and expose the Hangfire dashboard at `/hangfire` for operational visibility. This establishes the background job processing foundation that future epics rely on for:
- Preferred slot swap detection (EP-002)
- Appointment reminder dispatch (EP-005)
- Document processing queue (EP-DATA-II)
- Notification delivery retry (EP-011)

Key deliverables:
1. **NuGet packages** — `Hangfire` 1.8+, `Hangfire.PostgreSql` 1.20+, `Hangfire.AspNetCore` 1.8+.
2. **Hangfire service registration in `Program.cs`** — `AddHangfire` with PostgreSQL storage (connection string from `ConnectionStrings:DefaultConnection`) + `AddHangfireServer` with worker count from config.
3. **Dashboard route** — `UseHangfireDashboard("/hangfire")` with `DashboardOptions.Authorization` restricted to Admin role only (prevents unauthenticated dashboard access — OWASP A01).
4. **Startup ping job** — On first-run startup, enqueue a no-op `PingJob` to validate queue execution within 30 seconds (AC-2).
5. **`PingJob` class** — Simple `IJob`-style class logging `"Hangfire ping job executed"` at INFO level; the implementation verifies end-to-end Hangfire connectivity without side effects.
6. **README documentation** — Hangfire schema prefix, dashboard URL, worker count config key, and first-run ping job behaviour.

## Dependent Tasks
- **us_003/task_001** — Foundational — PostgreSQL connection (`ConnectionStrings:DefaultConnection`) must be configured before Hangfire PostgreSQL storage can connect.
- **us_004/task_002** — Same-story-chain — Admin role must exist in `AspNetRoles` (seeded by RoleSeeder) before the dashboard authorization filter can enforce it.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Infrastructure/Jobs/PingJob.cs` | Backend — No-op startup validation job |
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Backend — Add Hangfire + Hangfire.PostgreSql + Hangfire.AspNetCore NuGet refs |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Register Hangfire storage, server, dashboard; enqueue startup PingJob |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — Add `Hangfire` config section (WorkerCount, DashboardTitle) |
| MODIFY | `README.md` | Documentation — Hangfire setup, schema prefix, dashboard URL, worker count |

## Implementation Plan

1. **Add NuGet packages**
   ```bash
   cd src/PropelIQ.Api
   dotnet add package Hangfire --version 1.8.*
   dotnet add package Hangfire.PostgreSql --version 1.20.*
   dotnet add package Hangfire.AspNetCore --version 1.8.*
   ```

2. **Add Hangfire config section to `appsettings.json`**
   ```json
   {
     "Hangfire": {
       "WorkerCount": 5,
       "DashboardTitle": "PropelIQ Background Jobs"
     }
   }
   ```
   `WorkerCount: 5` is the default for a single-node deployment. Tune upward if document processing or reminder dispatch queues become bottlenecks. Configured via appsettings to allow override without redeployment.

3. **Create `PingJob`**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Jobs/PingJob.cs
   namespace PropelIQ.Api.Infrastructure.Jobs;

   public class PingJob
   {
       private readonly ILogger<PingJob> _logger;

       public PingJob(ILogger<PingJob> logger) => _logger = logger;

       public void Execute()
       {
           _logger.LogInformation("Hangfire ping job executed. Background job processor is operational.");
       }
   }
   ```
   `PingJob` has no side effects — it exists solely to confirm that Hangfire dequeues and executes a job from PostgreSQL. DI-injected `ILogger` ensures Serilog captures the execution confirmation at INFO level.

4. **Register Hangfire in `Program.cs`**
   ```csharp
   var hangfireConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
       ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

   builder.Services.AddHangfire(config => config
       .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
       .UseSimpleAssemblyNameTypeSerializer()
       .UseRecommendedSerializerSettings()
       .UsePostgreSqlStorage(options =>
       {
           options.UseNpgsqlConnection(hangfireConnectionString);
       }));

   builder.Services.AddHangfireServer(options =>
   {
       options.WorkerCount = builder.Configuration.GetValue<int>("Hangfire:WorkerCount", defaultValue: 5);
   });
   ```
   `SetDataCompatibilityLevel(CompatibilityLevel.Version_180)` locks the job serialization format to Hangfire 1.8.x, ensuring in-flight jobs created before a deployment upgrade are still deserializable on the new version (AC-4).

5. **Wire Hangfire dashboard with Admin-only authorization**
   After `var app = builder.Build()`:
   ```csharp
   var dashboardOptions = new DashboardOptions
   {
       DashboardTitle = builder.Configuration["Hangfire:DashboardTitle"] ?? "PropelIQ Jobs",
       Authorization = [new HangfireAdminAuthorizationFilter()]
   };
   app.UseHangfireDashboard("/hangfire", dashboardOptions);
   ```
   `HangfireAdminAuthorizationFilter` implementation:
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Jobs/HangfireAdminAuthorizationFilter.cs
   using Hangfire.Dashboard;

   namespace PropelIQ.Api.Infrastructure.Jobs;

   public class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
   {
       public bool Authorize(DashboardContext context)
       {
           var httpContext = context.GetHttpContext();
           return httpContext.User.Identity?.IsAuthenticated == true
               && httpContext.User.IsInRole("Admin");
       }
   }
   ```
   Unauthenticated or non-Admin requests to `/hangfire` are rejected by this filter. The dashboard is not accessible by Patient or Staff roles.

6. **Enqueue startup `PingJob` on first-run**
   After `app.UseHangfireDashboard(...)`:
   ```csharp
   // Startup ping — validates Hangfire queue connectivity (AC-2)
   using (var scope = app.Services.CreateScope())
   {
       var backgroundJobClient = scope.ServiceProvider.GetRequiredService<IBackgroundJobClient>();
       backgroundJobClient.Enqueue<PingJob>(job => job.Execute());
       var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
       logger.LogInformation("Hangfire startup ping job enqueued. Expect execution within 30 seconds.");
   }
   ```
   The enqueued job ID is not tracked here — the PingJob logs its own execution via Serilog, which provides the INFO confirmation required by AC-2.

7. **Document in README**
   Under `## Backend Deployment`:
   - Hangfire uses the same `ConnectionStrings:DefaultConnection` PostgreSQL database
   - Hangfire creates its own `hangfire` schema — no conflicts with EF Core tables
   - Dashboard available at: `https://<host>/hangfire` (Admin login required)
   - Worker count: configured via `Hangfire:WorkerCount` in appsettings (default: 5)
   - First-run startup: a no-op `PingJob` is enqueued and executes within ~30 seconds; INFO log confirms queue is operational

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── PropelIQ.Api.csproj         ← MODIFY: add Hangfire NuGet refs
│       ├── Program.cs                   ← MODIFY: register Hangfire + dashboard + enqueue PingJob
│       ├── appsettings.json            ← MODIFY: add Hangfire config section
│       └── Infrastructure/
│           └── Jobs/                   ← CREATE
└── README.md                           ← MODIFY: Hangfire setup docs
```

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `PropelIQ.Api.csproj` | Add Hangfire 1.8+, Hangfire.PostgreSql 1.20+, Hangfire.AspNetCore 1.8+ |
| CREATE | `Infrastructure/Jobs/PingJob.cs` | No-op job: logs INFO on execution; DI-injected ILogger |
| CREATE | `Infrastructure/Jobs/HangfireAdminAuthorizationFilter.cs` | IDashboardAuthorizationFilter: Admin-role only |
| MODIFY | `Program.cs` | AddHangfire (PostgreSQL storage, CompatibilityLevel 1.8x), AddHangfireServer, UseHangfireDashboard("/hangfire"), enqueue PingJob |
| MODIFY | `appsettings.json` | Add `Hangfire` section: WorkerCount, DashboardTitle |
| MODIFY | `README.md` | Hangfire schema prefix, dashboard URL, worker count config, first-run ping job note |

## External References
- [Hangfire — Getting started with ASP.NET Core](https://docs.hangfire.io/en/latest/getting-started/aspnet-core-applications.html)
- [Hangfire.PostgreSql — NuGet + configuration](https://github.com/frankhommers/Hangfire.PostgreSql)
- [Hangfire — Dashboard authorization](https://docs.hangfire.io/en/latest/configuration/using-dashboard.html#configuring-authorization)
- [Hangfire — CompatibilityLevel and serialization](https://docs.hangfire.io/en/latest/upgrade-guides/upgrading-to-hangfire-1.7.html#compatibility-level)
- [OWASP A01 — Broken Access Control: Dashboard protection](https://owasp.org/Top10/A01_2021-Broken_Access_Control/)

## Build Commands
```bash
# Add NuGet packages
cd src/PropelIQ.Api
dotnet add package Hangfire --version 1.8.*
dotnet add package Hangfire.PostgreSql --version 1.20.*
dotnet add package Hangfire.AspNetCore --version 1.8.*

# Build
dotnet build src/PropelIQ.Api

# Run — check Serilog output for:
# "Hangfire startup ping job enqueued. Expect execution within 30 seconds."
# "Hangfire ping job executed. Background job processor is operational."
dotnet run --project src/PropelIQ.Api

# Verify dashboard (Admin login required):
# GET https://localhost:<port>/hangfire
```

## Implementation Validation Strategy
- [ ] `dotnet build` exits code 0 after adding Hangfire packages
- [ ] On `dotnet run`, Serilog logs `"Hangfire startup ping job enqueued"` at INFO within 5 seconds of startup
- [ ] Within 30 seconds of startup, Serilog logs `"Hangfire ping job executed"` at INFO (AC-2)
- [ ] `/hangfire` dashboard is accessible with an Admin-role JWT session
- [ ] `/hangfire` returns HTTP 401/403 without a valid Admin session (OWASP A01)
- [ ] Hangfire tables are visible in PostgreSQL under the `hangfire` schema prefix — no name collision with EF Core tables
- [ ] `CompatibilityLevel.Version_180` is set in `AddHangfire` configuration

## Implementation Checklist
- [x] Run `dotnet add package Hangfire --version 1.8.*`
- [x] Run `dotnet add package Hangfire.PostgreSql --version 1.20.*`
- [x] Run `dotnet add package Hangfire.AspNetCore --version 1.8.*`
- [x] Create `Infrastructure/Jobs/PingJob.cs` — no-op job with `ILogger<PingJob>` logging INFO on execution
- [x] Create `Infrastructure/Jobs/HangfireAdminAuthorizationFilter.cs` — `IDashboardAuthorizationFilter` Admin-role check
- [x] Register `AddHangfire` in `Program.cs` with PostgreSQL storage, `CompatibilityLevel.Version_180`, and `UseRecommendedSerializerSettings`
- [x] Register `AddHangfireServer` with `WorkerCount` from `appsettings.json`
- [x] Wire `UseHangfireDashboard("/hangfire")` with `HangfireAdminAuthorizationFilter` in `DashboardOptions.Authorization`
- [x] Enqueue startup `PingJob` on app startup
- [x] Add `Hangfire` section to `appsettings.json` (WorkerCount: 5, DashboardTitle)
- [x] Add Hangfire setup documentation to README

## Evaluation Report

**Date:** 2026-05-06
**Build Result:** ✅ `dotnet build` — 0 Errors, 0 Warnings (verified)
**Packages Installed:**
- Hangfire 1.8.23
- Hangfire.AspNetCore 1.8.23
- Hangfire.PostgreSql 1.20.13

**Files Created:**
- `src/PropelIQ.Api/Infrastructure/Jobs/PingJob.cs` — no-op startup validation job with DI `ILogger<PingJob>`
- `src/PropelIQ.Api/Infrastructure/Jobs/HangfireAdminAuthorizationFilter.cs` — `IDashboardAuthorizationFilter` restricting dashboard to Admin role (OWASP A01)

**Files Modified:**
- `src/PropelIQ.Api/PropelIQ.Api.csproj` — three Hangfire NuGet refs added
- `src/PropelIQ.Api/Program.cs` — `AddHangfire` (PostgreSQL, `CompatibilityLevel.Version_180`), `AddHangfireServer` (WorkerCount from config), `UseHangfireDashboard("/hangfire")`, startup PingJob enqueue
- `src/PropelIQ.Api/appsettings.json` — `Hangfire:WorkerCount=5` and `Hangfire:DashboardTitle` added
- `README.md` — Hangfire setup section added under Cache Setup

**Acceptance Criteria Assessment:**
| Criterion | Status | Notes |
|-----------|--------|-------|
| AC-2: PingJob enqueued + executes within 30s | ⚠️ Pending live test | Requires PostgreSQL connection. Code path is correct: PingJob enqueued on startup; Serilog INFO confirms execution. |
| AC-4: In-flight jobs survive deployment | ✅ Code complete | `CompatibilityLevel.Version_180` locks serialization format; jobs created on 1.8.x deserialize on future 1.8.x versions. |
| OWASP A01: Dashboard access control | ✅ Complete | `HangfireAdminAuthorizationFilter` checks `IsAuthenticated && IsInRole("Admin")`. Patient/Staff roles rejected. |

**Pending (requires live environment):**
- Dashboard accessibility test with Admin JWT session
- Dashboard rejection test (unauthenticated / Staff role)
- `hangfire.*` schema creation confirmed in PostgreSQL
- PingJob INFO log confirmed in Serilog output within 30s of startup

