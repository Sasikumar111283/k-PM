---
title: "Task 001 – Reminder Configuration API and Template Token Handling"
task_id: "task_001"
story_id: "us_028"
epic: "EP-004"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_028 — Admin/Staff Reminder Configuration UI
- **Story Location:** .propel/context/tasks/EP-004/us_028/us_028.md
- **Acceptance Criteria:**
  - AC-1: Expose ReminderConfiguration records grouped by appointment type for SCR-021 load.
  - AC-2: Persist edits so future reminder jobs use updated settings while in-flight jobs remain unaffected.
  - AC-3: Create new interval/channel/template records for appointment types.
  - AC-4: Support merge-token dictionary compatibility and safe rendering in reminder dispatch.
- **Requirement Tags:** FR-025, NFR-014, TR-010, TR-011
- **Edge Cases:**
  - If last custom configuration is removed, keep system default fallback (72h/24h email) active and return fallback status metadata.
  - Unsupported merge tokens render as empty string at dispatch time and log warning without breaking send flow.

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

> Backend configuration and dispatch-contract task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| Email | MailKit SMTP | 4.x |
| SMS | Twilio free tier / TextBelt adapter | Latest |
| Observability | Serilog + NotificationLog | 3.x |

> This task ensures reminder scheduling reads live configuration for future runs only.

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
Implement backend management capabilities for reminder configurations so Admin/Staff UI operations can list, edit, and create interval settings per appointment type. The backend must preserve deterministic fallback behavior and non-breaking token substitution in downstream reminder dispatch.

This task owns API contracts, persistence operations, configuration grouping, and dispatch-time merge token handling safeguards.

## Dependent Tasks
- **EP-DATA-II/us_011** — Mandatory — ReminderConfiguration entity and storage model.
- **EP-TECH/us_005** — Mandatory — Hangfire scheduling infrastructure.
- **EP-TECH/us_006** — Mandatory — email/SMS adapters.
- **EP-004/us_027/task_001** — Recommended — scheduler/dispatcher integration consuming configuration records.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Notifications/Controllers/ReminderConfigurationsController.cs | CRUD endpoints for SCR-021 configuration management |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Services/ReminderConfigurationService.cs | Grouping, create/update/delete logic, fallback metadata |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Models/ReminderConfigurationDto.cs | Reminder configuration API contracts |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Models/ReminderTokenCatalog.cs | Supported merge-token catalog metadata |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Safe token substitution and unsupported-token warning logging |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/ReminderSchedulingService.cs | Preserve in-flight immutability via template snapshot enqueue |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Jobs/HighRiskReminderDispatchJob.cs | Carry template snapshot into dispatch execution |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/NotificationServiceExtensions.cs | Register reminder configuration service in DI |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Configuration/ReminderConfigurationConfiguration.cs | Appointment-type + interval + channel uniqueness index already present |

## Implementation Plan
1. Add API endpoints to list configurations grouped by appointment type and return fallback status markers.
2. Implement create and update commands with validation for interval/channel/template fields.
3. Enforce appointment-type + interval uniqueness to prevent duplicate schedules.
4. Ensure scheduler resolves latest settings for future jobs only and does not mutate already-enqueued jobs.
5. Add supported merge-token catalog endpoint/metadata for frontend inline documentation.
6. Update message composition to replace unsupported tokens with empty string and warning log.
7. Preserve resilient dispatch behavior so template issues never stop reminder sending.
8. Sequential execution checklist:
   - Add DTOs and service contracts.
   - Add grouped read and write endpoints.
   - Add resolver compatibility for future-job-only updates.
   - Add token handling warnings and fallback metadata.
   - Validate end-to-end scheduler integration behavior.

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
│           └── EP-004/
│               └── us_028/
│                   └── us_028.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes SCR-021 consumes backend contracts from this task and renders warnings/messages accordingly.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Notifications/Controllers/ReminderConfigurationsController.cs | Add ReminderConfiguration management endpoints |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Services/ReminderConfigurationService.cs | Implement grouped load and create/update/delete logic |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Models/ReminderConfigurationDto.cs | Define reminder configuration API contracts |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Models/ReminderTokenCatalog.cs | Publish supported template merge tokens |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Add safe unsupported-token rendering and warning logs |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/ReminderSchedulingService.cs | Preserve in-flight immutability via template snapshot at enqueue |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Jobs/HighRiskReminderDispatchJob.cs | Propagate template snapshot into dispatch call |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/NotificationServiceExtensions.cs | Register configuration API/services |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Configuration/ReminderConfigurationConfiguration.cs | ReminderConfiguration uniqueness constraint remains enforced |

## External References
- https://learn.microsoft.com/aspnet/core/web-api
- https://learn.microsoft.com/ef/core/modeling/indexes
- https://learn.microsoft.com/dotnet/core/extensions/logging

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] dotnet build succeeds for src/PropelIQ.Api
- [x] API returns ReminderConfiguration grouped by appointment type with current values
- [x] Updates persist and are reflected in newly scheduled reminders only
- [x] New interval configuration creation succeeds with validated channel/template fields
- [x] Removing last custom config preserves system default fallback metadata
- [x] Unsupported template tokens log warning and render as empty string without send failure
- [x] Scheduler/dispatch flow remains non-blocking and resilient

## Implementation Checklist
- [x] Add ReminderConfiguration grouped-read API contract
- [x] Add create/update APIs with field validation
- [x] Add uniqueness constraints for interval definitions
- [x] Integrate scheduler resolution for future jobs only
- [x] Expose supported merge-token catalog for UI hints
- [x] Add unsupported-token warning and safe substitution logic
- [x] Preserve fallback defaults when custom configuration is absent
- [x] Build and verify end-to-end configuration-to-dispatch behavior
