---
title: "Task 002 – Serilog 3.x Structured JSON Logging to Stdout"
task_id: "task_002"
story_id: "us_006"
epic: "EP-TECH"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 3
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_006 — Notification Adapters + Serilog Structured Logging
- **Story Location:** .propel/context/tasks/EP-TECH/us_006/us_006.md
- **Acceptance Criteria:**
  - AC-3: Any API request, background job execution, AI pipeline event, or unhandled exception → Serilog emits a log event to stdout as a single-line JSON object with fields: `timestamp`, `level`, `message`, `requestId`, `userId` (if authenticated), and `exception` (if applicable).
- **Edge Cases:**
  - (No logging-specific edge cases beyond general SMTP/SMS edge cases handled in task_001.)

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
| Logging Framework | Serilog | 3.x |
| Serilog Sink | Serilog.Sinks.Console | 5.x |
| Serilog Sink | Serilog.Sinks.File | 5.x |
| ASP.NET Core Integration | Serilog.AspNetCore | 8.x |
| Enrichers | Serilog.Enrichers.Environment + Serilog.Enrichers.Thread | 3.x |
| Formatter | Serilog.Formatting.Compact (`CompactJsonFormatter`) | 2.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> `CompactJsonFormatter` from `Serilog.Formatting.Compact` produces compact single-line JSON — this is the required stdout format per NFR-022. `Serilog.AspNetCore` adds two-stage initialization (bootstrap logger before app configuration completes) and HTTP request logging middleware. The rolling file sink (daily, 7-day retention) supplements stdout for on-host log review without requiring a log aggregator.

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
Configure Serilog 3.x as the sole logging provider for the ASP.NET Core backend (NFR-022). This task replaces the default Microsoft.Extensions.Logging console provider with Serilog's structured JSON output and establishes the log enrichment pipeline that all future features inherit automatically.

Key deliverables:
1. **Two-stage initialization** — a bootstrap `Log.Logger` is configured before the host builds (captures startup errors in structured JSON); the full logger replaces it after `builder.Build()`.
2. **Stdout JSON sink** — `CompactJsonFormatter` produces single-line JSON per log event. Every event includes `@t` (timestamp), `@l` (level), `@m` (message), `@x` (exception if present), plus enriched properties.
3. **Rolling file sink** — daily rolling file at `logs/propeliq-.log` with 7-day retention (supplementary; not required by NFR-022 but provides on-host fallback).
4. **Enrichers** — `WithMachineName()`, `WithThreadId()`, `WithEnvironmentName()` added globally; `requestId` and `userId` added per-request via `UseSerilogRequestLogging` middleware + `IDiagnosticContext`.
5. **`UseSerilogRequestLogging` middleware** — replaces the default ASP.NET Core HTTP request log with a Serilog-enriched structured event containing `RequestMethod`, `RequestPath`, `StatusCode`, `Elapsed`, and `UserId`.
6. **`UserIdEnricher` middleware** — extracts authenticated `userId` from the JWT `sub` claim and pushes it into `IDiagnosticContext` so every request log event carries the actor identity.
7. **`appsettings.json` log level overrides** — `MinimumLevel.Default` set to `Information`; `Microsoft.AspNetCore` overridden to `Warning` to suppress noisy framework logs; `Hangfire` overridden to `Information`.

> Serilog was partially configured in us_002/task_001 (two-stage init scaffold). This task **completes** that configuration with JSON formatting, enrichers, request logging middleware, and stdout sink — it does not re-scaffold from scratch.

## Dependent Tasks
- **us_002/task_001** — Foundational — Two-stage Serilog init scaffolded; this task extends it with JSON formatter + enrichers.
- **us_004/task_001** — Same-chain — JWT `sub` claim must exist for `userId` enrichment to work in authenticated requests.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Infrastructure/Logging/UserIdEnricher.cs` | Backend — Middleware: extracts JWT `sub` → pushes to `IDiagnosticContext` |
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Backend — Add Serilog.AspNetCore 8.x, Serilog.Sinks.File 5.x, Serilog.Formatting.Compact 2.x, Serilog.Enrichers.Environment 3.x, Serilog.Enrichers.Thread 3.x |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Complete Serilog config: CompactJsonFormatter stdout sink, rolling file sink, enrichers, UseSerilogRequestLogging, UserIdEnricher middleware |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — Add `Serilog` config section with MinimumLevel overrides |

## Implementation Plan

1. **Add NuGet packages**
   ```bash
   cd src/PropelIQ.Api
   dotnet add package Serilog.AspNetCore --version 8.*
   dotnet add package Serilog.Sinks.File --version 5.*
   dotnet add package Serilog.Formatting.Compact --version 2.*
   dotnet add package Serilog.Enrichers.Environment --version 3.*
   dotnet add package Serilog.Enrichers.Thread --version 3.*
   ```

2. **Complete two-stage Serilog initialization in `Program.cs`**
   Replace/extend the scaffold from us_002/task_001 with the full configuration:
   ```csharp
   // Stage 1 — Bootstrap logger (before host builds; captures startup errors)
   Log.Logger = new LoggerConfiguration()
       .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
       .Enrich.FromLogContext()
       .WriteTo.Console(new CompactJsonFormatter())
       .CreateBootstrapLogger();

   try
   {
       var builder = WebApplication.CreateBuilder(args);

       // Stage 2 — Full logger (reads appsettings.json Serilog section)
       builder.Host.UseSerilog((context, services, configuration) => configuration
           .ReadFrom.Configuration(context.Configuration)
           .ReadFrom.Services(services)
           .Enrich.FromLogContext()
           .Enrich.WithMachineName()
           .Enrich.WithThreadId()
           .Enrich.WithEnvironmentName()
           .WriteTo.Console(new CompactJsonFormatter())
           .WriteTo.File(
               new CompactJsonFormatter(),
               path: "logs/propeliq-.log",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 7));

       // ... all other builder registrations ...

       var app = builder.Build();

       // UseSerilogRequestLogging — replaces default HTTP request log
       app.UseSerilogRequestLogging(options =>
       {
           options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
           {
               diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
               var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
               if (!string.IsNullOrEmpty(userId))
                   diagnosticContext.Set("UserId", userId);
           };
       });

       // ... rest of middleware pipeline ...
       app.Run();
   }
   catch (Exception ex) when (ex is not HostAbortedException)
   {
       Log.Fatal(ex, "Application startup failed.");
   }
   finally
   {
       Log.CloseAndFlush();
   }
   ```
   `HostAbortedException` is excluded from the catch — it is thrown during `dotnet ef` tool execution and must not be treated as a startup failure.

3. **Create `UserIdEnricher` middleware**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Logging/UserIdEnricher.cs
   using Serilog.Context;

   namespace PropelIQ.Api.Infrastructure.Logging;

   public class UserIdEnricherMiddleware
   {
       private readonly RequestDelegate _next;

       public UserIdEnricherMiddleware(RequestDelegate next) => _next = next;

       public async Task InvokeAsync(HttpContext context)
       {
           var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

           // Push userId into Serilog LogContext for all log events within this request
           using (LogContext.PushProperty("UserId", userId ?? "anonymous"))
           {
               await _next(context);
           }
       }
   }
   ```
   Register in `Program.cs` after `UseAuthentication`:
   ```csharp
   app.UseMiddleware<UserIdEnricherMiddleware>();
   ```
   This ensures `UserId` appears in every log event within an authenticated HTTP request scope — satisfying the AC-3 requirement for `userId` in log events.

4. **Add Serilog config section to `appsettings.json`**
   ```json
   {
     "Serilog": {
       "MinimumLevel": {
         "Default": "Information",
         "Override": {
           "Microsoft": "Warning",
           "Microsoft.AspNetCore": "Warning",
           "Microsoft.EntityFrameworkCore": "Warning",
           "Hangfire": "Information",
           "System": "Warning"
         }
       }
     }
   }
   ```
   `Microsoft.EntityFrameworkCore` is suppressed to `Warning` to prevent EF Core query logs from flooding the output in production. Individual queries can be enabled per-environment in `appsettings.Development.json`.

5. **Verify log event shape against AC-3**
   A successful Serilog `CompactJsonFormatter` event for an authenticated API request should look like:
   ```json
   {"@t":"2026-05-06T10:23:45.123Z","@l":"Information","@m":"HTTP GET /api/v1/health responded 200 in 3.4 ms","RequestMethod":"GET","RequestPath":"/api/v1/health","StatusCode":200,"Elapsed":3.4,"UserId":"abc-123-def","MachineName":"PROPELIQ-SRV","ThreadId":12,"EnvironmentName":"Production"}
   ```
   Key fields mapping to AC-3:
   - `@t` → `timestamp`
   - `@l` → `level`
   - `@m` → `message`
   - `requestId` → provided by `HttpContext.TraceIdentifier` (auto-enriched by `UseSerilogRequestLogging`)
   - `UserId` → from JWT `sub` claim via `UserIdEnricherMiddleware`
   - `@x` → exception stack trace (present only when an exception occurs)

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── PropelIQ.Api.csproj              ← MODIFY: add Serilog.* packages
│       ├── Program.cs                        ← MODIFY: complete two-stage Serilog config
│       ├── appsettings.json                 ← MODIFY: add Serilog section
│       └── Infrastructure/
│           └── Logging/                     ← CREATE
└── README.md
```

> The `logs/` directory is created at runtime by the rolling file sink — it should be added to `.gitignore`.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `PropelIQ.Api.csproj` | Add Serilog.AspNetCore 8.x, Serilog.Sinks.File 5.x, Serilog.Formatting.Compact 2.x, Serilog.Enrichers.Environment 3.x, Serilog.Enrichers.Thread 3.x |
| CREATE | `Infrastructure/Logging/UserIdEnricherMiddleware.cs` | Middleware: push JWT `sub` as `UserId` into Serilog LogContext per request |
| MODIFY | `Program.cs` | Complete two-stage Serilog init: CompactJsonFormatter stdout + rolling file sinks; enrichers; `UseSerilogRequestLogging`; `UseMiddleware<UserIdEnricherMiddleware>` |
| MODIFY | `appsettings.json` | Add `Serilog.MinimumLevel` overrides (Microsoft/EF/Hangfire/System) |

## External References
- [Serilog.AspNetCore — Two-stage initialization pattern](https://github.com/serilog/serilog-aspnetcore#two-stage-initialization)
- [Serilog.AspNetCore — Request logging middleware](https://github.com/serilog/serilog-aspnetcore#request-logging)
- [Serilog.Formatting.Compact — CompactJsonFormatter](https://github.com/serilog/serilog-formatting-compact)
- [Serilog — LogContext.PushProperty (per-request enrichment)](https://github.com/serilog/serilog/wiki/Enrichment#the-log-context)
- [NFR-022 — Structured JSON stdout logging requirement](../../../docs/design.md)
- [Serilog — HostAbortedException exclusion (.NET 7+)](https://github.com/serilog/serilog-aspnetcore#net-6-and-later)

## Build Commands
```bash
# Add NuGet packages
cd src/PropelIQ.Api
dotnet add package Serilog.AspNetCore --version 8.*
dotnet add package Serilog.Sinks.File --version 5.*
dotnet add package Serilog.Formatting.Compact --version 2.*
dotnet add package Serilog.Enrichers.Environment --version 3.*
dotnet add package Serilog.Enrichers.Thread --version 3.*

# Build
dotnet build src/PropelIQ.Api

# Run — all stdout output should be single-line JSON objects
dotnet run --project src/PropelIQ.Api

# Make a request — check log event for required fields:
# curl http://localhost:5000/api/v1/health
# Expected stdout line: {"@t":"...","@l":"Information","@m":"HTTP GET /api/v1/health responded 200...","UserId":"anonymous","MachineName":"..."}
```

## Implementation Validation Strategy
- [ ] `dotnet build` exits code 0 after adding Serilog packages
- [ ] All stdout output from `dotnet run` is valid single-line JSON (no plain-text log lines)
- [ ] Every log line contains `@t`, `@l`, `@m` fields
- [ ] `GET /api/v1/health` produces a request log event with `RequestMethod`, `RequestPath`, `StatusCode`, `Elapsed` fields
- [ ] Authenticated request produces a log event with `UserId` set to the JWT `sub` value (not `"anonymous"`)
- [ ] Unauthenticated request produces a log event with `UserId` set to `"anonymous"`
- [ ] An unhandled exception produces a log event with `@x` field containing the exception stack trace
- [ ] `logs/propeliq-<date>.log` is created in the application directory with the same JSON format
- [ ] `Microsoft.AspNetCore` framework logs do NOT appear at `Information` level (suppressed to `Warning`)

## Implementation Checklist
- [x] Run `dotnet add package Serilog.AspNetCore --version 8.*` (was already installed at 8.0.3)
- [x] Run `dotnet add package Serilog.Sinks.File --version 5.*` (was already installed at 5.0.0)
- [x] Run `dotnet add package Serilog.Formatting.Compact --version 2.*` (added: 2.0.0)
- [x] Run `dotnet add package Serilog.Enrichers.Environment --version 3.*` (added: 3.0.1)
- [x] Run `dotnet add package Serilog.Enrichers.Thread --version 3.*` (added: 3.1.0)
- [x] Create `Infrastructure/Logging/UserIdEnricherMiddleware.cs` — pushes JWT `sub` as `UserId` property into `LogContext` per request
- [x] Complete `Program.cs` two-stage Serilog init: bootstrap logger + full logger via `builder.Host.UseSerilog`; `CompactJsonFormatter` stdout sink; rolling file sink (7-day retention); `WithMachineName`, `WithThreadId`, `WithEnvironmentName` enrichers
- [x] Wire `app.UseSerilogRequestLogging` with `EnrichDiagnosticContext` callback setting `UserId` from JWT claim
- [x] Register `app.UseMiddleware<UserIdEnricherMiddleware>()` after `UseAuthentication` in `Program.cs`
- [x] Add `Serilog` section to `appsettings.json` with `MinimumLevel.Override` for Microsoft, EF Core, Hangfire, System namespaces
- [ ] Verify: `dotnet run` stdout shows only compact JSON lines; `@x` present on exception events; `UserId` present on authenticated requests

## Evaluation Report

**Date:** 2026-05-07
**Build Result:** ✅ `dotnet build` — 0 Errors, 0 Warnings (verified)
**Packages Installed:**
- Serilog.Formatting.Compact 2.0.0 (new)
- Serilog.Enrichers.Environment 3.0.1 (new)
- Serilog.Enrichers.Thread 3.1.0 (new)
- Serilog.AspNetCore 8.0.3 (pre-existing)
- Serilog.Sinks.Console 5.0.1 (pre-existing)
- Serilog.Sinks.File 5.0.0 (pre-existing)

**Files Created:**
- `src/PropelIQ.Api/Infrastructure/Logging/UserIdEnricherMiddleware.cs` — pushes `UserId` (JWT sub or "anonymous") into `LogContext` per request

**Files Modified:**
- `Program.cs`:
  - Stage 1 bootstrap: now uses `CompactJsonFormatter` stdout sink + `LogEventLevel.Warning` Microsoft override
  - Stage 2 full logger: `builder.Host.UseSerilog` now uses `ReadFrom.Services`, `WithMachineName`, `WithThreadId`, `WithEnvironmentName`, `CompactJsonFormatter` on both console and rolling file sinks (7-day retention)
  - `app.UseSerilogRequestLogging` added with `EnrichDiagnosticContext` (RequestHost, UserId)
  - `app.UseMiddleware<UserIdEnricherMiddleware>()` added after `UseAuthentication`
  - `catch` block updated to `when (ex is not HostAbortedException)` to prevent false-positive fatal logs during `dotnet ef` tool runs
- `appsettings.json`: Serilog section replaced with `MinimumLevel.Override` structure (Microsoft/EF Core/Hangfire/System all at Warning); no `WriteTo` in config (sinks are code-driven to guarantee `CompactJsonFormatter`)
- `appsettings.Development.json`: Serilog section corrected to `MinimumLevel.Override` nested structure

**Acceptance Criteria Assessment:**
| Criterion | Status | Notes |
|-----------|--------|-------|
| AC-3: Single-line JSON with timestamp/level/message/requestId/userId/exception | ✅ Code complete | `CompactJsonFormatter` emits `@t`/`@l`/`@m`/`@x`; `UserId` via `UserIdEnricherMiddleware`; `RequestId` via `UseSerilogRequestLogging` |

**Pending (requires live run):**
- `dotnet run` confirms all stdout lines are valid JSON (no plain-text lines)
- Authenticated request shows `UserId` = JWT sub value
- Unauthenticated request shows `UserId` = `"anonymous"`
- Exception event shows `@x` field with stack trace
