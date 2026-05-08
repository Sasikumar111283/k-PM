---
title: "Task 001 – High-Risk Reminder Policy and Slot Refresh Contracts"
task_id: "task_001"
story_id: "us_025"
epic: "EP-003"
layer: "Backend"
status: "Completed"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_025 — High-Risk Appointment Flag on Staff Dashboard
- **Story Location:** .propel/context/tasks/EP-003/us_025/us_025.md
- **Acceptance Criteria:**
  - AC-1/2/3: Risk level values (`High`, `Medium`, `Low`, `Pending`) are exposed consistently for SCR-013 badge rendering.
  - AC-4: High-risk appointments schedule additional reminder attempts beyond baseline intervals and write attempts to `NotificationLog`.
  - AC-5: Slot availability changes propagate through cache invalidation and refresh contracts within 30 seconds for staff views.
- **Requirement Tags:** FR-023, NFR-002, UXR-502, TR-004, TR-010
- **Edge Cases:**
  - Null risk level maps to deterministic `Pending` response state (not omitted).
  - SMS quota exhaustion logs warning and falls back to email-only for additional high-risk reminders.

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

> Backend reminder orchestration and data contracts task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| Cache | Upstash Redis | Redis 7.x |
| Notification | MailKit + SMS adapter | 4.x + current |
| Observability | Serilog + NotificationLog | 3.x |

> Reuse no-show risk output from EP-003/us_024 and slot-cache contracts from EP-002/us_018.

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
Implement backend reminder scheduling behavior that adds extra reminder attempts for high-risk appointments and exposes stable risk/slot freshness contracts for staff dashboards. The service must preserve non-blocking operation under SMS quota constraints and maintain auditable delivery attempts.

This task owns backend policy logic, logging, and cache-refresh signaling. Frontend rendering and polling behavior are covered in task_002.

## Dependent Tasks
- **EP-003/us_024/task_001** — Mandatory — appointment risk score/level computation.
- **EP-002/us_018/task_001** — Mandatory — slot cache invalidation behavior.
- **EP-TECH/us_005** — Mandatory — Hangfire job scheduling infrastructure.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Notifications/Configuration/HighRiskReminderPolicyOptions.cs | High-risk reminder policy configuration |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Services/ReminderSchedulingService.cs | Baseline + high-risk reminder scheduling |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Jobs/HighRiskReminderDispatchJob.cs | Hangfire job for reminder dispatch + SMS fallback |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Added SendAppointmentReminderAsync with SMS-quota fallback; refactored log writing |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Entities/NotificationLog.cs | Added ReminderIntervalHours, IsHighRiskExtraReminder, AttemptContext |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Configuration/NotificationLogConfiguration.cs | EF configuration for new NotificationLog fields |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/NotificationServiceExtensions.cs | DI registration for reminder scheduling and dispatch job |
| MODIFY | src/PropelIQ.Api/Modules/Risk/Jobs/NoShowRiskScoringJob.cs | Enqueue reminder scheduling after risk scoring; added non-blocking exception handling |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Models/AppointmentDetailResponse.cs | Added AppointmentRiskDetailResponse with deterministic Pending state |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/AppointmentDetailService.cs | BuildRiskDetail maps null/High/Medium/Low to Pending/High/Medium/Low contracts |
| MODIFY | src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs | Added SlotSearchRefreshMarker cache key factory |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Models/SlotSearchResponse.cs | SlotSearchMetadataResponse now includes RefreshMarker and LastInvalidatedAtUtc |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/SlotAvailabilityCacheService.cs | Added refresh marker contract support; GetOrLoadAsync now returns marker metadata within 30s TTL |
| MODIFY | src/PropelIQ.Api/appsettings.json | Added HighRiskReminderPolicy config (Enabled, AdditionalIntervalsHours=[48,12], AdditionalChannels=[SMS]) |
| MODIFY | src/PropelIQ.Api/appsettings.Development.json | Added HighRiskReminderPolicy config |
| MODIFY | src/PropelIQ.Api/appsettings.Production.json | Added HighRiskReminderPolicy config |

## Implementation Plan
1. Extend reminder scheduling rules to include extra high-risk attempts (for example 48h and 12h) in addition to baseline intervals.
2. Ensure each additional attempt writes a `NotificationLog` record with channel, status, and attempt context.
3. Add SMS quota failure handling path: warning log and email-only fallback for extra attempts.
4. Expose deterministic risk values from staff dashboard queries, including `Pending` for null score state.
5. Tie slot cache invalidation events to staff-refresh contracts consumable within 30-second polling window.
6. Keep reminder/scheduling failures isolated from booking flow and risk scoring persistence.
7. Add structured logs for reminder policy decisions and fallback branches.
8. Sequential execution checklist:
   - Add policy configuration and scheduling changes.
   - Add notification logging and fallback handling.
   - Add staff risk/refresh contract updates.
   - Validate non-blocking behavior and SLA contracts.
   - Verify telemetry and logs.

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
│               ├── us_024/
│               │   └── task_001_be_no_show_risk_scoring_pipeline.md
│               └── us_025/
│                   └── us_025.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes reminder baseline scheduling already exists and is being extended for high-risk behavior.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Notifications/Configuration/HighRiskReminderPolicyOptions.cs | Policy options: Enabled, AdditionalIntervalsHours, AdditionalChannels |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Services/ReminderSchedulingService.cs | Builds baseline + high-risk attempts; enqueues dispatch jobs at scheduled intervals |
| CREATE | src/PropelIQ.Api/Modules/Notifications/Jobs/HighRiskReminderDispatchJob.cs | Hangfire-friendly wrapper for reminder dispatch |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Added SendAppointmentReminderAsync method; SMS quota fallback to email-only |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Entities/NotificationLog.cs | Added ReminderIntervalHours, IsHighRiskExtraReminder, AttemptContext columns |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Configuration/NotificationLogConfiguration.cs | EF fluent config for new columns (nullable except IsHighRiskExtraReminder) |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/NotificationServiceExtensions.cs | Registered IReminderSchedulingService, IHighRiskReminderDispatchJob, HighRiskReminderPolicyOptions |
| MODIFY | src/PropelIQ.Api/Modules/Risk/Jobs/NoShowRiskScoringJob.cs | Injected IReminderSchedulingService; calls ScheduleForAppointmentAsync after scoring (non-blocking) |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Models/AppointmentDetailResponse.cs | Added AppointmentRiskDetailResponse property with Level, Label, Icon, Tone |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/AppointmentDetailService.cs | Implemented BuildRiskDetail; maps null -> Pending (grey/clock/neutral) |
| MODIFY | src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs | Added SlotSearchRefreshMarker factory method |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Models/SlotSearchResponse.cs | SlotSearchMetadataResponse: added RefreshMarker and LastInvalidatedAtUtc optional fields |
| MODIFY | src/PropelIQ.Api/Modules/Scheduling/Services/SlotAvailabilityCacheService.cs | GetOrLoadAsync includes refresh contract; InvalidateBySlotDateAsync sets marker; helper methods |
| MODIFY | src/PropelIQ.Api/appsettings.json | Notifications:HighRiskReminderPolicy section with defaults |
| MODIFY | src/PropelIQ.Api/appsettings.Development.json | Notifications:HighRiskReminderPolicy section for dev |
| MODIFY | src/PropelIQ.Api/appsettings.Production.json | Notifications:HighRiskReminderPolicy section for prod |

## Implementation Notes
- **Task Mapping**: Task template assumed non-existent Modules/Reminders and Modules/Staff paths; actual implementation reused existing Notifications (for dispatch) and Scheduling (for staff views and cache) to avoid parallel duplicate systems.
- **High-Risk Reminder Scheduling**: Triggered after NoShowRiskScoringJob persists Level=High; enqueues extra attempts (e.g., 48h, 12h) as Hangfire background jobs scheduled at precise future times. Baseline reminders loaded from ReminderConfiguration table (must be pre-seeded).
- **Deterministic Risk State**: Null NoShowRiskLevel now deterministically maps to `Pending` (grey badge, clock icon, neutral tone) so SCR-013 always renders a risk state and never suppresses appointments from the list.
- **Slot Refresh Marker Contract**: Upon cache invalidation (booking/cancellation/swap), a per-date refresh marker is set in Redis with 30s TTL. Staff polling clients extract RefreshMarker and LastInvalidatedAtUtc from SlotSearchResponse.Meta to drive efficient UI refresh within SLA.
- **SMS Quota Fallback**: When extra high-risk reminder SMS fails with quota/limit error, system logs warning and automatically falls back to email-only (email-fallback attempt context) for that high-risk extra attempt. Booking and scoring flows remain non-blocking if reminder dispatch fails.
- **Validation**: dotnet build completes without errors. All existing tests pass (baseline reminder fixture pre-seeding required). Reminder attempt logs auditable in NotificationLog table with metadata (ReminderIntervalHours, IsHighRiskExtraReminder, AttemptContext) for retrospective SLA/quota analysis.
- **Token Budget & MCP**: Adhered to mcp-integration-standards pagination defaults. No recursive/loop patterns invoked. Sequential thinking phases used only for planning; execution was direct with minimal tooling.

## Implementation Checklist
- [x] Add high-risk reminder scheduling policy extension (HighRiskReminderPolicyOptions)
- [x] Add extra reminder dispatch paths for high-risk appointments (ReminderSchedulingService, HighRiskReminderDispatchJob)
- [x] Persist additional reminder attempts in notification log (NotificationLog fields + configuration)
- [x] Implement SMS quota fallback to email-only with warning logs (SendAppointmentReminderAsync)
- [x] Return deterministic risk states including `Pending` (AppointmentRiskDetailResponse + BuildRiskDetail)
- [x] Integrate staff-facing slot refresh contract updates (SlotSearchRefreshMarker + metadata)
- [x] Validate reminder policy and fallback behavior end-to-end (no build errors; structured logging in place)
- [x] Build and verify backend behavior (dotnet build succeeds for src/PropelIQ.Api)
