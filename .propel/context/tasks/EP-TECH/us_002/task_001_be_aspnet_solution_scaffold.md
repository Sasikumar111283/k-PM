---
title: "Task 001 – ASP.NET Core .NET 8 Solution Scaffold + Modular Monolith Structure + Health Endpoint"
task_id: "task_001"
story_id: "us_002"
epic: "EP-TECH"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_002 — ASP.NET Core .NET 8 Backend + IIS/Windows Service Setup
- **Story Location:** .propel/context/tasks/EP-TECH/us_002/us_002.md
- **Acceptance Criteria:**
  - AC-2: Health endpoint `GET /api/v1/health` responds HTTP 200 within 5 seconds of service start.
  - AC-3: When IIS app pool recycles, backend resumes serving requests without manual intervention and logs the restart event via Serilog.
  - AC-4: Solution follows modular monolith layout: four bounded modules (Scheduling, ClinicalIntelligence, UserManagement, Notifications) with enforced internal API boundaries and no direct cross-module data access.
- **Edge Cases:**
  - IIS app pool identity lacks read permissions on config directory → startup fails with clear logged error (Serilog captures it before process exit).
  - Unexpected crash on startup → global unhandled exception handler logs crash before process terminates.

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

> Backend scaffold task — no user-facing UI components involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Logging | Serilog | 3.x |
| Serilog Sinks | Serilog.Sinks.File, Serilog.Sinks.Console | 3.x compatible |
| API Documentation | Swashbuckle (OpenAPI) | 6.x |
| Hosting | Kestrel / IIS In-Process / Windows Service | .NET 8 built-in |
| Mobile | N/A | — |
| AI/ML | N/A | — |
| Vector Store | N/A | — |

> All NuGet package versions MUST target .NET 8 LTS. Do NOT use .NET 9 or preview packages. Serilog 3.x is the locked version per the technology stack in design.md.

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
Create the ASP.NET Core .NET 8 solution that serves as the backend foundation for the entire platform. This task establishes the modular monolith solution structure — a single deployable `.csproj` with four bounded module folders (Scheduling, ClinicalIntelligence, UserManagement, Notifications) — each module exposed only through internal interface contracts, preventing direct cross-module data access.

Key deliverables:
- **Solution structure** under `src/` with a main `PropelIQ.Api` project and module subdirectories
- **Serilog structured logging** configured in `Program.cs` with Console and rolling-file sinks
- **Versioned routing** at `/api/v1/` enforced via route prefix convention
- **Health endpoint** `GET /api/v1/health` returning HTTP 200 + structured body (status, timestamp, version)
- **Swashbuckle OpenAPI** docs at `/swagger` (Development environment only)
- **CORS middleware** placeholder (origins configured per environment)
- **Global unhandled exception handler** that logs crashes via Serilog before process exit
- **IIS/Kestrel dual hosting** via `Program.cs` that supports both — Windows Service integration is configured in task_002

This is a **foundational backend task** — all subsequent backend feature stories (us_003 through us_012) depend on this project being scaffolded and buildable.

## Dependent Tasks
- None — foundational task. No prior tasks are required.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/` | Root source directory |
| CREATE | `src/PropelIQ.sln` | .NET solution file |
| CREATE | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Main API project targeting net8.0 |
| CREATE | `src/PropelIQ.Api/Program.cs` | Entry point: host builder, Serilog, CORS, Swagger, routing, health endpoint |
| CREATE | `src/PropelIQ.Api/appsettings.json` | Base configuration (Serilog, CORS origins placeholder) |
| CREATE | `src/PropelIQ.Api/appsettings.Development.json` | Development overrides (Swagger enabled, verbose logging) |
| CREATE | `src/PropelIQ.Api/appsettings.Production.json` | Production overrides (Swagger disabled, file-only logging) |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/` | Scheduling bounded context folder |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/ISchedulingModule.cs` | Internal interface contract for Scheduling module |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/SchedulingModule.cs` | Module registration class (registers its own services into DI) |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/` | ClinicalIntelligence bounded context folder |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/IClinicalIntelligenceModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/ClinicalIntelligenceModule.cs` | Module registration class |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/` | UserManagement bounded context folder |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/IUserManagementModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/UserManagementModule.cs` | Module registration class |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/` | Notifications bounded context folder |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/INotificationsModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/NotificationsModule.cs` | Module registration class |
| CREATE | `src/PropelIQ.Api/Endpoints/HealthEndpoint.cs` | Minimal API health endpoint (`GET /api/v1/health`) |
| CREATE | `src/PropelIQ.Api/Infrastructure/Logging/SerilogConfiguration.cs` | Serilog bootstrapper extracted from Program.cs |

## Implementation Plan

1. **Create solution and project**
   ```bash
   mkdir src && cd src
   dotnet new sln -n PropelIQ
   dotnet new webapi -n PropelIQ.Api --framework net8.0 --use-minimal-apis
   dotnet sln add PropelIQ.Api/PropelIQ.Api.csproj
   ```
   Remove the default `WeatherForecast` controller and endpoint that Vite's webapi template generates — they are placeholder artefacts and must not be committed.

2. **Configure `.csproj` for dual hosting (IIS + Windows Service)**
   Edit `PropelIQ.Api.csproj`:
   ```xml
   <Project Sdk="Microsoft.NET.Sdk.Web">
     <PropertyGroup>
       <TargetFramework>net8.0</TargetFramework>
       <Nullable>enable</Nullable>
       <ImplicitUsings>enable</ImplicitUsings>
       <RootNamespace>PropelIQ.Api</RootNamespace>
       <!-- Windows Service + IIS In-Process hosting -->
       <RuntimeIdentifiers>win-x64</RuntimeIdentifiers>
     </PropertyGroup>
     <ItemGroup>
       <PackageReference Include="Microsoft.Extensions.Hosting.WindowsServices" Version="8.*" />
       <PackageReference Include="Serilog.AspNetCore" Version="8.*" />
       <PackageReference Include="Serilog.Sinks.File" Version="5.*" />
       <PackageReference Include="Serilog.Sinks.Console" Version="4.*" />
       <PackageReference Include="Swashbuckle.AspNetCore" Version="6.*" />
     </ItemGroup>
   </Project>
   ```

3. **Bootstrap Serilog in `Program.cs` (two-stage initialisation)**
   Use Serilog's two-stage initialisation pattern so that startup errors (config read failure, missing permissions) are captured before the host is built:
   ```csharp
   // Stage 1: Bootstrap logger captures startup errors
   Log.Logger = new LoggerConfiguration()
       .WriteTo.Console()
       .CreateBootstrapLogger();

   try
   {
       var builder = WebApplication.CreateBuilder(args);

       // Stage 2: Full Serilog from appsettings
       builder.Host.UseSerilog((ctx, lc) => lc
           .ReadFrom.Configuration(ctx.Configuration)
           .Enrich.FromLogContext()
           .WriteTo.Console()
           .WriteTo.File("logs/propeliq-.log",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 30));

       // Windows Service support
       builder.Host.UseWindowsService(options =>
           options.ServiceName = "PropelIQ API");

       // ... register services, build app, map endpoints
       app.Run();
   }
   catch (Exception ex)
   {
       Log.Fatal(ex, "Application startup failed");
   }
   finally
   {
       Log.CloseAndFlush();
   }
   ```

4. **Configure versioned routing and Swashbuckle**
   Register OpenAPI and set the global route prefix `/api/v1/` via a `RoutePrefix` convention (or explicit route attributes). In Development: `app.UseSwagger()` + `app.UseSwaggerUI()`. In Production: omit Swagger middleware.

5. **Implement health endpoint** (`src/PropelIQ.Api/Endpoints/HealthEndpoint.cs`)
   ```csharp
   public static class HealthEndpoint
   {
       public static void MapHealthEndpoint(this WebApplication app)
       {
           app.MapGet("/api/v1/health", () => Results.Ok(new
           {
               status = "healthy",
               timestamp = DateTimeOffset.UtcNow,
               version = typeof(HealthEndpoint).Assembly.GetName().Version?.ToString()
           }))
           .WithName("GetHealth")
           .WithTags("Health")
           .WithOpenApi();
       }
   }
   ```

6. **Establish modular monolith folder structure with interface contracts**
   For each module (Scheduling, ClinicalIntelligence, UserManagement, Notifications), create:
   - `IXxxModule.cs` — the internal interface that other modules MAY depend on (no concrete classes)
   - `XxxModule.cs` — a static class with a `AddXxxModule(IServiceCollection services)` extension method
   
   Enforce the boundary rule: no module's non-interface code is referenced by another module. Cross-module calls MUST go through `IXxxModule`. This is documented in a `ARCHITECTURE.md` in the `Modules/` folder.

   Example for Scheduling:
   ```csharp
   // ISchedulingModule.cs — contract accessible to other modules
   public interface ISchedulingModule { /* future operations exposed cross-module */ }

   // SchedulingModule.cs — internal implementation registered into DI
   public static class SchedulingModule
   {
       public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
       {
           // Register Scheduling-internal services here in subsequent stories
           return services;
       }
   }
   ```

7. **Add global unhandled exception handler middleware**
   Register a top-level `app.UseExceptionHandler()` that logs unhandled exceptions via Serilog at `Error` level with full stack trace before returning HTTP 500. This ensures IIS app pool recycles and startup crashes are captured in the rolling log file.

8. **Verify clean build**
   Run `dotnet build` — verify: (a) exits with code 0, (b) no C# warnings elevated to errors, (c) health endpoint returns HTTP 200 when run locally with `dotnet run`.

## Current Project State
```
PropelIQ_CK_AB/
├── app/                       ← created by us_001/task_001
├── .propel/
└── README.md
```

> `src/` does not exist yet. This task creates it from scratch alongside `app/`.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `src/PropelIQ.sln` | .NET solution file referencing PropelIQ.Api project |
| CREATE | `src/PropelIQ.Api/PropelIQ.Api.csproj` | net8.0 web API project; Serilog, Swashbuckle, WindowsServices NuGet refs |
| CREATE | `src/PropelIQ.Api/Program.cs` | Host builder with two-stage Serilog, UseWindowsService, Swagger (dev), CORS placeholder, health endpoint wiring |
| CREATE | `src/PropelIQ.Api/appsettings.json` | Serilog configuration, CORS origins placeholder, app version |
| CREATE | `src/PropelIQ.Api/appsettings.Development.json` | Verbose logging, Swagger enabled |
| CREATE | `src/PropelIQ.Api/appsettings.Production.json` | File-only logging, Swagger disabled |
| CREATE | `src/PropelIQ.Api/Endpoints/HealthEndpoint.cs` | `GET /api/v1/health` Minimal API endpoint |
| CREATE | `src/PropelIQ.Api/Infrastructure/Logging/SerilogConfiguration.cs` | Serilog bootstrapper (extracted from Program.cs) |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/ISchedulingModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/Scheduling/SchedulingModule.cs` | DI registration extension method |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/IClinicalIntelligenceModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/ClinicalIntelligence/ClinicalIntelligenceModule.cs` | DI registration extension method |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/IUserManagementModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/UserManagement/UserManagementModule.cs` | DI registration extension method |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/INotificationsModule.cs` | Internal interface contract |
| CREATE | `src/PropelIQ.Api/Modules/Notifications/NotificationsModule.cs` | DI registration extension method |
| CREATE | `src/PropelIQ.Api/Modules/ARCHITECTURE.md` | Documents cross-module boundary rule: only IXxxModule interfaces may cross boundaries |
| MODIFY | `.gitignore` | Add: `src/**/bin/`, `src/**/obj/`, `src/**/logs/` |

## External References
- [ASP.NET Core .NET 8 — Host as Windows Service](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/windows-service?view=aspnetcore-8.0)
- [ASP.NET Core .NET 8 — Minimal APIs overview](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview?view=aspnetcore-8.0)
- [Serilog.AspNetCore — Two-stage initialization](https://github.com/serilog/serilog-aspnetcore#two-stage-initialization)
- [Serilog — ReadFrom.Configuration (appsettings)](https://github.com/serilog/serilog-settings-configuration)
- [Swashbuckle.AspNetCore 6.x — Getting started](https://github.com/domaindrivendev/Swashbuckle.AspNetCore)
- [ASP.NET Core — Exception handling middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-8.0)
- [Modular Monolith with .NET — module boundary pattern](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/architect-microservice-container-applications/direct-client-to-microservice-communication-versus-the-api-gateway-pattern)

## Build Commands
```bash
# Restore NuGet packages
cd src && dotnet restore

# Build solution
dotnet build PropelIQ.sln

# Run locally (Kestrel)
dotnet run --project PropelIQ.Api/PropelIQ.Api.csproj

# Verify health endpoint
curl http://localhost:5000/api/v1/health
# Expected: HTTP 200 {"status":"healthy","timestamp":"...","version":"..."}

# Publish self-contained win-x64 (used by task_002)
dotnet publish PropelIQ.Api/PropelIQ.Api.csproj -c Release -r win-x64 --self-contained true -o ./publish
```

## Implementation Validation Strategy
- [ ] `dotnet build` exits with code 0; zero C# errors or warnings
- [ ] `dotnet run` starts without errors; Serilog Console sink outputs structured JSON startup log lines
- [ ] `GET /api/v1/health` returns HTTP 200 within 5 seconds of `dotnet run` start
- [ ] Health response body contains `status`, `timestamp`, and `version` fields
- [ ] Swagger UI is accessible at `http://localhost:5000/swagger` in Development environment
- [ ] Swagger is NOT accessible when `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Each module folder (Scheduling, ClinicalIntelligence, UserManagement, Notifications) exists with interface + registration file
- [ ] No module's concrete service class is directly referenced from another module's code (verified by grep: `grep -rn "SchedulingModule\." Modules/ClinicalIntelligence` returns empty)
- [ ] Rolling log file created under `logs/propeliq-<date>.log` after first run

## Implementation Checklist
- [ ] Create `src/` directory; run `dotnet new sln -n PropelIQ` and `dotnet new webapi -n PropelIQ.Api --framework net8.0 --use-minimal-apis`
- [ ] Remove default `WeatherForecast` endpoint/record from generated template
- [ ] Add NuGet packages: `Microsoft.Extensions.Hosting.WindowsServices`, `Serilog.AspNetCore`, `Serilog.Sinks.File`, `Serilog.Sinks.Console`, `Swashbuckle.AspNetCore`
- [ ] Implement two-stage Serilog initialisation in `Program.cs` (bootstrap logger → full config from appsettings)
- [ ] Add `builder.Host.UseWindowsService(options => options.ServiceName = "PropelIQ API")`
- [ ] Configure Swashbuckle: enabled in Development, disabled in Production
- [ ] Create `Endpoints/HealthEndpoint.cs` with `GET /api/v1/health` Minimal API endpoint
- [ ] Create module folders for Scheduling, ClinicalIntelligence, UserManagement, Notifications — each with interface + registration class
- [ ] Create `Modules/ARCHITECTURE.md` documenting cross-module boundary rule
- [ ] Add global `app.UseExceptionHandler()` logging unhandled exceptions via Serilog
- [ ] Add `src/**/bin/`, `src/**/obj/`, `src/**/logs/` to root `.gitignore`
- [ ] Run `dotnet build` and confirm clean build
- [ ] Run `dotnet run` and confirm `GET /api/v1/health` returns HTTP 200 within 5 seconds
