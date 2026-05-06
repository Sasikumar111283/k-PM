---
title: "Task 002 – IIS Deployment Config + Windows Service Registration + Publish Profile"
task_id: "task_002"
story_id: "us_002"
epic: "EP-TECH"
layer: "Infrastructure"
status: "Not Started"
estimated_effort_hours: 2
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_002 — ASP.NET Core .NET 8 Backend + IIS/Windows Service Setup
- **Story Location:** .propel/context/tasks/EP-TECH/us_002/us_002.md
- **Acceptance Criteria:**
  - AC-1: `dotnet publish` targeting `win-x64` produces a self-contained executable deployable as a Windows Service and an IIS application — no Docker required.
  - AC-3: When the IIS application pool recycles, the backend resumes serving requests without manual intervention and logs the restart event via Serilog.
- **Edge Cases:**
  - IIS app pool identity lacks read permissions on config directory → startup fails with a clear logged error; README documents required IIS identity permissions.
  - Unexpected crash on startup → Windows Service restart policy set to "Restart on failure"; crash is logged before process exit via the global exception handler configured in task_001.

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

> Infrastructure deployment configuration only — no user-facing UI components involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend Runtime | .NET 8 LTS | 8.x |
| IIS Integration | ASP.NET Core Module v2 (ANCM) | IIS 10 |
| Windows Service | `Microsoft.Extensions.Hosting.WindowsServices` | 8.x |
| Publish Target | `win-x64` self-contained | .NET 8 |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> This task exclusively targets Windows Server / IIS 10 (TR-015). No Linux-specific configuration is produced. Docker and container runtimes are explicitly excluded per spec.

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
Configure all deployment artefacts needed to host the PropelIQ API on Windows infrastructure as both an IIS-hosted web application and a Windows Service. This task creates the `web.config` (IIS ANCM handler), a `win-x64` publish profile, and a Windows Service installation script — together enabling `dotnet publish` to produce a fully deployable package with zero manual configuration on the server.

Key deliverables:
- **`web.config`** with ASP.NET Core Module v2 `aspNetCore` handler (in-process hosting model)
- **Publish profile** `Properties/PublishProfiles/win-x64-self-contained.pubxml` targeting `win-x64` self-contained release
- **Windows Service install script** `scripts/install-service.ps1` using `sc.exe` with restart-on-failure policy
- **Windows Service uninstall script** `scripts/uninstall-service.ps1`
- **README documentation** of IIS setup steps, required app pool identity permissions, and deployment commands

**Dependency:** task_001 must complete first — the ASP.NET Core project (`PropelIQ.Api.csproj`) must exist before deployment files can be added to it.

## Dependent Tasks
- **task_001** — Foundational — `src/PropelIQ.Api/PropelIQ.Api.csproj` must exist before publish profile and web.config can be added to the project.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/web.config` | Infrastructure — IIS ANCM v2 handler configuration |
| CREATE | `src/PropelIQ.Api/Properties/PublishProfiles/win-x64-self-contained.pubxml` | Infrastructure — `dotnet publish` profile |
| CREATE | `scripts/install-service.ps1` | Infrastructure — Windows Service install with restart-on-failure policy |
| CREATE | `scripts/uninstall-service.ps1` | Infrastructure — Windows Service stop and delete |
| MODIFY | `README.md` | Documentation — IIS setup, app pool identity permissions, deployment commands, service install steps |

## Implementation Plan

1. **Create `web.config` for IIS in-process hosting**  
   IIS requires `web.config` to map requests to the ANCM v2 handler. Use **in-process** hosting model (same process as IIS worker) for lower latency than out-of-process:
   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <configuration>
     <location path="." inheritInChildApplications="false">
       <system.webServer>
         <handlers>
           <add name="aspNetCore" path="*" verb="*"
                modules="AspNetCoreModuleV2"
                resourceType="Unspecified" />
         </handlers>
         <aspNetCore processPath=".\PropelIQ.Api.exe"
                     arguments=""
                     stdoutLogEnabled="false"
                     stdoutLogFile=".\logs\stdout"
                     hostingModel="inprocess">
           <environmentVariables>
             <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
           </environmentVariables>
         </aspNetCore>
       </system.webServer>
     </location>
   </configuration>
   ```
   `stdoutLogEnabled` is set to `false` in production — Serilog handles all logging via the rolling file sink. `stdoutLogFile` is pre-configured as a fallback for ANCM startup failures only.

2. **Create `win-x64-self-contained.pubxml` publish profile**  
   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <Project ToolsVersion="4.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
     <PropertyGroup>
       <WebPublishMethod>FileSystem</WebPublishMethod>
       <PublishProvider>FileSystem</PublishProvider>
       <LastUsedBuildConfiguration>Release</LastUsedBuildConfiguration>
       <LastUsedPlatform>Any CPU</LastUsedPlatform>
       <RuntimeIdentifier>win-x64</RuntimeIdentifier>
       <SelfContained>true</SelfContained>
       <PublishSingleFile>false</PublishSingleFile>
       <Configuration>Release</Configuration>
       <TargetFramework>net8.0</TargetFramework>
       <publishUrl>./publish</publishUrl>
       <DeleteExistingFiles>false</DeleteExistingFiles>
     </PropertyGroup>
   </Project>
   ```
   `SelfContained=true` embeds the .NET 8 runtime in the output — no .NET installation is required on the target Windows Server. `PublishSingleFile=false` keeps the output as separate DLLs for easier debugging and symbol loading in IIS.

3. **Create Windows Service install script (`scripts/install-service.ps1`)**  
   ```powershell
   #Requires -RunAsAdministrator
   param(
       [string]$PublishPath = "C:\inetpub\propeliq\api",
       [string]$ServiceName = "PropelIQ API"
   )

   $exePath = Join-Path $PublishPath "PropelIQ.Api.exe"

   if (-not (Test-Path $exePath)) {
       Write-Error "Executable not found at: $exePath. Run dotnet publish first."
       exit 1
   }

   # Create or update the service
   if (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue) {
       Write-Host "Service '$ServiceName' already exists — updating binPath..."
       sc.exe config $ServiceName binPath= "`"$exePath`""
   } else {
       Write-Host "Creating service '$ServiceName'..."
       sc.exe create $ServiceName binPath= "`"$exePath`"" start= auto
   }

   # Set restart-on-failure policy: restart after 60s on 1st, 2nd, 3rd+ failure
   sc.exe failure $ServiceName reset= 86400 actions= restart/60000/restart/60000/restart/60000

   # Start the service
   Start-Service -Name $ServiceName
   Write-Host "Service '$ServiceName' started successfully."
   ```
   The `sc.exe failure` command configures the "Restart on failure" policy that the user story edge case requires — the service automatically restarts after a crash without operator intervention.

4. **Create Windows Service uninstall script (`scripts/uninstall-service.ps1`)**  
   ```powershell
   #Requires -RunAsAdministrator
   param([string]$ServiceName = "PropelIQ API")

   if (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue) {
       Stop-Service -Name $ServiceName -Force
       sc.exe delete $ServiceName
       Write-Host "Service '$ServiceName' stopped and deleted."
   } else {
       Write-Warning "Service '$ServiceName' not found — nothing to uninstall."
   }
   ```

5. **Document IIS setup and required permissions in README.md**  
   Add a `## Backend Deployment` section to `README.md` covering:
   - **Prerequisites**: Windows Server + IIS 10 + ASP.NET Core Module v2 installed (link: ANCM download)
   - **Publish command**: `dotnet publish src/PropelIQ.Api/PropelIQ.Api.csproj /p:PublishProfile=win-x64-self-contained -o ./publish`
   - **IIS Setup steps**: Create site → point to `./publish/` → configure app pool (No Managed Code) → grant app pool identity `Read+Execute` on publish folder + `Modify` on `logs/` subfolder
   - **Required app pool identity permissions**:
     ```
     icacls "C:\inetpub\propeliq\api" /grant "IIS AppPool\PropelIQ":(RX)
     icacls "C:\inetpub\propeliq\api\logs" /grant "IIS AppPool\PropelIQ":(M)
     ```
   - **Windows Service deploy**: `scripts/install-service.ps1 -PublishPath "C:\inetpub\propeliq\api"`
   - **Verify health**: `curl http://localhost/api/v1/health`

6. **Verify publish output**  
   Run `dotnet publish` with the publish profile — confirm: (a) `PropelIQ.Api.exe` exists in output, (b) `web.config` is present in output, (c) `appsettings.Production.json` is present, (d) no Docker files or Linux-specific artefacts in output.

## Current Project State
```
PropelIQ_CK_AB/
├── app/                              ← created by us_001/task_001
├── src/                              ← created by us_002/task_001
│   ├── PropelIQ.sln
│   └── PropelIQ.Api/
│       ├── PropelIQ.Api.csproj
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── appsettings.Production.json
│       ├── Endpoints/HealthEndpoint.cs
│       ├── Infrastructure/Logging/SerilogConfiguration.cs
│       └── Modules/
│           ├── Scheduling/
│           ├── ClinicalIntelligence/
│           ├── UserManagement/
│           └── Notifications/
├── .propel/
└── README.md
```

> This task adds `web.config`, `Properties/PublishProfiles/`, and `scripts/` on top of the task_001 scaffold.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | `src/PropelIQ.Api/web.config` | IIS ANCM v2 in-process handler; stdoutLog disabled; Production environment variable |
| CREATE | `src/PropelIQ.Api/Properties/PublishProfiles/win-x64-self-contained.pubxml` | `dotnet publish` profile: Release, win-x64, self-contained, output to ./publish |
| CREATE | `scripts/install-service.ps1` | Windows Service create/update with restart-on-failure policy (60s delay, 3 attempts) |
| CREATE | `scripts/uninstall-service.ps1` | Windows Service stop + delete |
| MODIFY | `README.md` | Add `## Backend Deployment` section with IIS setup steps, icacls permission commands, service install commands, and health verification |

## External References
- [ASP.NET Core .NET 8 — IIS hosting with web.config](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/iis/?view=aspnetcore-8.0)
- [ASP.NET Core Module v2 — In-process vs Out-of-process hosting](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/aspnet-core-module?view=aspnetcore-8.0#hosting-models)
- [ASP.NET Core .NET 8 — Host as Windows Service](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/windows-service?view=aspnetcore-8.0)
- [dotnet publish — self-contained win-x64 deployments](https://learn.microsoft.com/en-us/dotnet/core/deploying/deploy-with-cli#self-contained-deployment)
- [sc.exe failure — Windows Service restart policy](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/sc-failure)
- [icacls — IIS AppPool identity file permissions](https://learn.microsoft.com/en-us/iis/manage/configuring-security/application-pool-identities#configuring-iis-virtual-directory-permissions)

## Build Commands
```powershell
# Publish self-contained win-x64 release
dotnet publish src/PropelIQ.Api/PropelIQ.Api.csproj `
  /p:PublishProfile=win-x64-self-contained `
  -o ./publish

# Verify executable and web.config are present
Test-Path ./publish/PropelIQ.Api.exe   # must be $true
Test-Path ./publish/web.config         # must be $true

# Install as Windows Service (run as Administrator)
.\scripts\install-service.ps1 -PublishPath ".\publish"

# Verify service health after start
Invoke-WebRequest http://localhost:5000/api/v1/health | Select-Object StatusCode
# Expected: StatusCode 200

# Uninstall service
.\scripts\uninstall-service.ps1
```

## Implementation Validation Strategy
- [ ] `dotnet publish /p:PublishProfile=win-x64-self-contained` exits with code 0
- [ ] `publish/PropelIQ.Api.exe` exists in publish output (self-contained executable)
- [ ] `publish/web.config` exists and contains `aspNetCore` handler with `hostingModel="inprocess"`
- [ ] `publish/appsettings.Production.json` is present in publish output
- [ ] No Docker files (`Dockerfile`, `docker-compose.yml`) exist anywhere in `src/` or `publish/`
- [ ] `scripts/install-service.ps1` runs without error on a Windows host and creates service "PropelIQ API"
- [ ] `GET http://localhost:5000/api/v1/health` returns HTTP 200 when running as a Windows Service
- [ ] `sc.exe qfailure "PropelIQ API"` shows restart-on-failure policy with 60000ms delay
- [ ] README `## Backend Deployment` section documents IIS identity permission `icacls` commands

## Implementation Checklist
- [ ] Create `src/PropelIQ.Api/web.config` with ANCM v2 in-process handler configuration
- [ ] Create `src/PropelIQ.Api/Properties/PublishProfiles/win-x64-self-contained.pubxml` with Release, win-x64, SelfContained=true
- [ ] Create `scripts/install-service.ps1` with `sc.exe create`, `sc.exe failure` restart policy, and `Start-Service`
- [ ] Create `scripts/uninstall-service.ps1` with `Stop-Service` and `sc.exe delete`
- [ ] Add `## Backend Deployment` section to README with IIS prerequisites, publish command, app pool identity permissions, service install, and health verify commands
- [ ] Run `dotnet publish /p:PublishProfile=win-x64-self-contained -o ./publish` and confirm clean output
- [ ] Verify `PropelIQ.Api.exe` and `web.config` are both present in `./publish/`
- [ ] Verify no Docker or container artefacts are in the publish output
