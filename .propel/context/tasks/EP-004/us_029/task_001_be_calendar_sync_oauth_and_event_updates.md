---
title: "Task 001 – Calendar Sync OAuth and Event Update Orchestration"
task_id: "task_001"
story_id: "us_029"
epic: "EP-004"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_029 — Google Calendar and Outlook Calendar Sync
- **Story Location:** .propel/context/tasks/EP-004/us_029/us_029.md
- **Acceptance Criteria:**
  - AC-1: Support Google Calendar and Microsoft Graph OAuth 2.0 authorization initiation and callback from booking confirmation flow.
  - AC-2: Create calendar event with appointment date, time, appointment type, location placeholder, and cancellation link within 2 minutes of booking confirmation.
  - AC-3: Update existing synced event on reschedule or preferred-slot swap instead of delete-and-recreate.
  - AC-4: Calendar sync failures are logged at WARN level and never block booking confirmation.
- **Requirement Tags:** FR-026, TR-012, NFR-018
- **Edge Cases:**
  - Revoked authorization disables future sync attempts until reauthorization and logs auth failures at WARN level.
  - Calendar API quota/network failures are logged without impacting booking outcome.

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

> Backend integration and sync orchestration task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| Calendar | Google Calendar API + Microsoft Graph API | v3 / v1.0 |
| Auth | OAuth 2.0 per user + JWT app auth | .NET 8 |
| Observability | Serilog + AuditLog | 3.x |

> This task must preserve non-blocking booking confirmation per NFR-018.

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
Implement per-user calendar authorization and synchronization so confirmed appointments can be created and later updated in Google Calendar or Outlook. The pipeline must handle OAuth state securely, persist provider-specific event references, and perform create or update operations asynchronously without delaying booking or appointment change flows.

This task owns OAuth callback handling, event create/update orchestration, token lifecycle handling, and resilient warning-only failure behavior.

## Dependent Tasks
- **EP-004/us_026/task_001** — Mandatory — booking confirmation async orchestration baseline.
- **EP-003/us_022/task_001** — Recommended — reschedule update trigger source.
- **EP-003/us_023/task_001** — Recommended — preferred-slot swap trigger source.
- **EP-TECH/us_005** — Mandatory — Hangfire background processing.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Controllers/CalendarAuthController.cs | Start OAuth flow and handle provider callbacks |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Services/CalendarSyncService.cs | Create/update provider events and handle provider dispatch |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Services/CalendarAuthStateService.cs | Manage secure OAuth state and provider linking |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarConnectionDto.cs | Calendar provider and authorization state contracts |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarEventReference.cs | Persist provider event identifiers per appointment |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Jobs/CalendarSyncJob.cs | Hangfire job entrypoint for non-blocking sync execution |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Configuration/CalendarConnectionConfiguration.cs | Persistence mapping for OAuth connection metadata |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Configuration/CalendarEventReferenceConfiguration.cs | Persistence mapping for event reference tracking |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarConnection.cs | Persist OAuth tokens, expiry, and revocation metadata |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarProvider.cs | Provider enum for Google/Microsoft routing |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarSyncOptions.cs | OAuth and provider endpoint configuration contracts |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/CalendarSyncModule.cs | Calendar sync module DI registration |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Enqueue post-confirmation calendar sync when authorization exists |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/AppointmentLifecycleService.cs | Trigger update flow on reschedule with reference reassignment |
| MODIFY | src/PropelIQ.Api/Modules/Swap/Services/PreferredSlotSwapService.cs | Trigger update sync for preferred-slot swap changes |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register calendar connection and event reference entities |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add CalendarSync OAuth/provider configuration placeholders |
| MODIFY | src/PropelIQ.Api/Program.cs | Register calendar sync services, clients, and OAuth endpoints |

## Implementation Plan
1. Add Google and Microsoft authorization start/callback endpoints with per-user OAuth 2.0 state validation.
2. Persist provider authorization metadata and token references for authorized patients.
3. Add asynchronous calendar event create job after booking confirmation when authorization is present.
4. Persist provider event IDs on successful creation for later update operations.
5. Trigger provider update calls on reschedule and swap flows, reusing existing event references.
6. Handle revoked tokens, quota failures, and network errors as warning-only outcomes with sync suppression until reauthorization when applicable.
7. Ensure booking and appointment update responses are never blocked by calendar sync failures.
8. Sequential execution checklist:
   - Add OAuth contracts and callbacks.
   - Add connection persistence and event reference storage.
   - Add create job from booking confirmation.
   - Add update job from reschedule and swap flows.
   - Add failure handling and warning-only logging.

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
│               └── us_029/
│                   └── us_029.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes provider credentials and redirect URIs are supplied via environment configuration.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Controllers/CalendarAuthController.cs | Add provider authorization and callback endpoints |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Services/CalendarSyncService.cs | Implement create and update sync orchestration |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Services/CalendarAuthStateService.cs | Manage OAuth state and authorization linkage |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarConnectionDto.cs | Define provider authorization contracts |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarEventReference.cs | Store external calendar event references |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Jobs/CalendarSyncJob.cs | Add Hangfire calendar sync execution entrypoint |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Configuration/CalendarConnectionConfiguration.cs | Add CalendarConnection EF mapping |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Configuration/CalendarEventReferenceConfiguration.cs | Add CalendarEventReference EF mapping |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarConnection.cs | Add OAuth connection persistence model |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarProvider.cs | Add provider enum contracts |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/Models/CalendarSyncOptions.cs | Add provider endpoint/options configuration model |
| CREATE | src/PropelIQ.Api/Modules/CalendarSync/CalendarSyncModule.cs | Add calendar module registration extension |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/BookingService.cs | Queue sync after booking confirmation |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/AppointmentLifecycleService.cs | Queue update sync for reschedule events |
| MODIFY | src/PropelIQ.Api/Modules/Swap/Services/PreferredSlotSwapService.cs | Queue update sync for swap events |
| MODIFY | src/PropelIQ.Api/Infrastructure/Data/PropelIQDbContext.cs | Register calendar sync entities and mappings |
| MODIFY | src/PropelIQ.Api/appsettings.json | Add CalendarSync OAuth and provider settings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register calendar sync dependencies and routes |

## External References
- https://developers.google.com/calendar/api/v3/reference/events
- https://learn.microsoft.com/graph/api/event-update
- https://learn.microsoft.com/aspnet/core/security/authentication/social/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [x] dotnet build succeeds for src/PropelIQ.Api
- [x] Google and Microsoft OAuth flow can be initiated and callback state is validated
- [x] Authorized booking creates calendar event within expected async window
- [x] Reschedule or swap updates existing calendar event instead of recreating it
- [x] Revoked auth and quota failures are logged at WARN level without blocking booking
- [x] Booking confirmation and appointment updates remain successful when sync fails
- [x] Provider event references persist correctly for later updates

## Implementation Checklist
- [x] Add Google and Microsoft OAuth start/callback endpoints
- [x] Persist provider authorization state and token references
- [x] Implement async event creation after booking confirmation
- [x] Persist provider event references on successful sync
- [x] Implement event update flow for reschedule and swap
- [x] Handle revoked auth, quota, and network failures as warning-only outcomes
- [x] Keep booking and update responses non-blocking
- [x] Build and verify end-to-end calendar sync behavior
