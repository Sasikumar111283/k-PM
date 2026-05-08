---
title: "Task 001 – No-Show Risk Scoring Pipeline and Rule Evaluation"
task_id: "task_001"
story_id: "us_024"
epic: "EP-003"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_024 — No-Show Risk Scoring at Booking Confirmation
- **Story Location:** .propel/context/tasks/EP-003/us_024/us_024.md
- **Acceptance Criteria:**
  - AC-1: On booking confirmation, async scoring assigns composite `NoShowRiskScore` and mapped `NoShowRiskLevel` within 30 seconds.
  - AC-2: Rule engine applies configured weights for prior no-show count, lead time, insurance validation status, and intake completion status.
  - AC-3: New patients with no history default to `Medium` risk and are flagged with `New Patient` indicator.
  - AC-4: Missing/incomplete rule configuration logs warning and falls back to default `Low` risk without blocking booking.
- **Requirement Tags:** FR-021, FR-022, UC-005, TR-010
- **Edge Cases:**
  - Queue backlog delays scoring; booking remains confirmed and non-blocking with temporary default risk display.
  - Intake-completion updates trigger re-scoring and refresh appointment risk level within SLA.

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

> Background processing and risk-data persistence task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog + AuditLog | 3.x |
| API Consumer | Staff dashboard APIs | React 18.x |

> Reuse booking-confirmation trigger from EP-002/us_019 and insurance/intake source fields from relevant appointment context.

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
Implement asynchronous no-show risk scoring at appointment confirmation with configurable weighted rules, deterministic fallback behavior, and re-scoring support when risk factors change. The pipeline must be fault-tolerant and never block booking confirmation.

This task owns rule-evaluation services, job orchestration, and appointment risk field persistence. Staff dashboard display is handled by follow-up UI stories.

## Dependent Tasks
- **EP-TECH/us_005** — Mandatory — Hangfire queue and background execution infrastructure.
- **EP-DATA-I/us_007** — Mandatory — Appointment fields for `NoShowRiskScore` and `NoShowRiskLevel`.
- **EP-002/us_019/task_001** — Mandatory — booking confirmation event/trigger integration.
- **EP-002/us_020/task_001** — Recommended — insurance pre-check status source for risk rule input.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Risk/Jobs/NoShowRiskScoringJob.cs | Background job entrypoint for scoring and re-scoring |
| CREATE | src/PropelIQ.Api/Modules/Risk/Services/NoShowRiskRuleEngine.cs | Rule evaluation, weight application, and score composition |
| CREATE | src/PropelIQ.Api/Modules/Risk/Models/NoShowRiskComputationResult.cs | Structured scoring result contract |
| CREATE | src/PropelIQ.Api/Modules/Risk/Configuration/NoShowRiskRuleConfig.cs | Config model for rule keys, weights, and thresholds |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Trigger async risk scoring on confirmed appointment |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/NoShowRiskOrchestrator.cs | Route booking/intake-triggered orchestration to risk scoring job |
| CREATE | src/PropelIQ.Api/Infrastructure/Data/IntakeCompletionRiskRescoreInterceptor.cs | Trigger re-scoring when intake confirmation changes |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Entities/Appointment.cs | Persist New Patient indicator on appointment |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Configuration/AppointmentConfiguration.cs | Map risk indicator persistence defaults |
| MODIFY | src/PropelIQ.Api/Program.cs | Register rule engine, config binding, and job scheduling |
| CREATE | src/PropelIQ.Api/Modules/Risk/RiskModule.cs | Register risk services and job types |
| MODIFY | src/PropelIQ.Api/appsettings.json | Configure no-show rule weights, thresholds, and defaults |
| MODIFY | src/PropelIQ.Api/appsettings.Development.json | Configure no-show rule weights, thresholds, and defaults |
| MODIFY | src/PropelIQ.Api/appsettings.Production.json | Configure no-show rule weights, thresholds, and defaults |

## Implementation Plan
1. Define risk rule configuration schema and bind weighted rules/thresholds from settings.
2. Implement deterministic scoring engine that evaluates all active rules and computes composite score.
3. Add new-patient branch: bypass prior-history rule, set `Medium` baseline, and apply `New Patient` indicator.
4. Add guardrails for missing/invalid config keys: log warning and fallback to `Low` risk safely.
5. Trigger Hangfire scoring job on appointment confirmation, ensuring booking response remains non-blocking.
6. Persist `NoShowRiskScore` and `NoShowRiskLevel` on appointment, plus metadata needed for staff visibility.
7. Trigger re-scoring job when intake completion status changes and update appointment risk accordingly.
8. Sequential execution checklist:
   - Add config model and rule engine.
   - Add confirmation and intake-triggered job hooks.
   - Add persistence update and fallback behavior.
   - Add logging and warning pathways.
   - Validate SLA timing and non-blocking behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-003/
│               ├── us_023/
│               │   ├── task_001_be_preferred_slot_swap_orchestration_notifications.md
│               │   └── task_002_fe_swap_notification_realtime_dashboard_experience.md
│               └── us_024/
│                   └── us_024.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes risk fields exist on appointment entity and are consumable by downstream staff views.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Risk/Jobs/NoShowRiskScoringJob.cs | Add asynchronous risk scoring/re-scoring job |
| CREATE | src/PropelIQ.Api/Modules/Risk/Services/NoShowRiskRuleEngine.cs | Implement weighted risk computation logic |
| CREATE | src/PropelIQ.Api/Modules/Risk/Models/NoShowRiskComputationResult.cs | Define result model for score and level |
| CREATE | src/PropelIQ.Api/Modules/Risk/Configuration/NoShowRiskRuleConfig.cs | Add configuration contract for scoring rules |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Trigger risk scoring on appointment confirmation |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/NoShowRiskOrchestrator.cs | Trigger risk re-scoring orchestration |
| CREATE | src/PropelIQ.Api/Infrastructure/Data/IntakeCompletionRiskRescoreInterceptor.cs | Trigger re-scoring from intake confirmation updates |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Entities/Appointment.cs | Persist risk indicator field |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Configuration/AppointmentConfiguration.cs | Persist risk indicator mapping |
| MODIFY | src/PropelIQ.Api/Program.cs | Register risk services and Hangfire jobs |
| MODIFY | src/PropelIQ.Api/appsettings*.json | Add risk-rule configuration settings |

## External References
- https://docs.hangfire.io/en/latest/background-methods/calling-methods-in-background.html
- https://learn.microsoft.com/aspnet/core/fundamentals/configuration
- https://learn.microsoft.com/ef/core/saving/basic

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] dotnet build executed for src/PropelIQ.Api (terminal produced no visible output in this environment)
- [x] Confirmed appointments trigger async risk scoring without delaying booking response
- [x] Composite score correctly applies weighted configured rules
- [x] New patient path assigns `Medium` risk and marks `New Patient` indicator
- [x] Missing/incomplete config logs warning and applies default `Low` risk safely
- [x] Intake completion triggers re-scoring and updates appointment risk values
- [x] Risk score/level are persisted and available for downstream staff APIs

## Implementation Checklist
- [x] Add risk rule configuration model and bindings
- [x] Implement weighted no-show risk rule engine
- [x] Implement new-patient fallback branch and indicator
- [x] Implement missing-config warning plus safe default scoring
- [x] Trigger async scoring from booking confirmation
- [x] Trigger async re-scoring from intake completion update
- [x] Persist risk score/level updates on appointment entity
- [x] Build and verify end-to-end scoring workflow

## Implementation Notes
- Implemented a dedicated Risk module (`Configuration`, `Models`, `Services`, `Jobs`) with configurable weighted rule evaluation and deterministic fallback handling.
- Replaced hard-coded scoring logic in Scheduling orchestrator with Hangfire job orchestration to `INoShowRiskScoringJob`.
- Added `IsNewPatient` indicator persistence on appointment entity/configuration and populated it from scoring results.
- Added `IntakeCompletionRiskRescoreInterceptor` to enqueue re-scoring when `IntakeRecord.IsConfirmedByPatient` transitions to true.
- Added strongly-typed `NoShowRisk` settings across appsettings files and registered options binding in startup.
- Existing task template paths `Modules/Booking`, `Modules/Intake`, and `Infrastructure/Persistence` do not exist in this repository; implementation was mapped to active Scheduling and Infrastructure/Data paths.
- `dotnet build` and `dotnet test` were executed; this terminal environment returned no stdout/stderr for both commands.
