---
title: "Task 001 – Multi-Channel Reminder Scheduler and Delivery Orchestration"
task_id: "task_001"
story_id: "us_027"
epic: "EP-004"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_027 — Automated Multi-Channel Appointment Reminders
- **Story Location:** .propel/context/tasks/EP-004/us_027/us_027.md
- **Acceptance Criteria:**
  - AC-1: Scheduler dispatches both SMS and email for confirmed appointments using ReminderConfiguration intervals.
  - AC-2: Reminder content includes appointment date, time, appointment type, cancellation link, and reschedule link in email.
  - AC-3: High no-show risk appointments receive additional reminder windows (for example 48h and 12h).
  - AC-4: SMS delivery retries up to 3 attempts with exponential backoff and writes failed NotificationLog visible to Staff.
  - AC-5: Cancelled appointments are re-checked at execution time and skipped silently without dispatch.
- **Requirement Tags:** FR-024, UC-006, NFR-014, TR-010, TR-011
- **Edge Cases:**
  - Missing ReminderConfiguration falls back to default intervals (72h, 24h email reminders) and logs warning.
  - Missing patient phone number skips SMS and continues with email-only reminder path.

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

> Background scheduler and notification delivery orchestration only.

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

> This task follows deterministic FR-024 behavior and excludes FR-024 entries marked [UNCLEAR] in spec.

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
Implement a durable reminder scheduling and dispatch pipeline that sends email and SMS reminders for confirmed appointments at configured intervals. The flow must support high-risk escalation windows, robust retry behavior for SMS failures, and safe execution-time checks so cancelled appointments never receive reminders.

This task owns scheduler orchestration, reminder content composition, delivery retries, and failure tracking for staff visibility.

## Dependent Tasks
- **EP-TECH/us_005** — Mandatory — Hangfire durable scheduling and retries.
- **EP-TECH/us_006** — Mandatory — MailKit SMTP and SMS adapter baseline.
- **EP-DATA-II/us_011** — Mandatory — NotificationLog and ReminderConfiguration persistence.
- **EP-003/us_024/task_001** — Recommended — no-show risk classification input.
- **EP-003/us_025/task_001** — Recommended — high-risk reminder policy alignment.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Reminders/Jobs/AppointmentReminderDispatchJob.cs | Hangfire job entry point for reminder execution |
| CREATE | src/PropelIQ.Api/Modules/Reminders/Services/ReminderScheduleResolver.cs | Resolve standard and high-risk reminder intervals |
| CREATE | src/PropelIQ.Api/Modules/Reminders/Services/ReminderMessageComposer.cs | Build SMS/email payloads with required content and links |
| CREATE | src/PropelIQ.Api/Modules/Reminders/Models/ReminderDispatchContext.cs | Reminder execution contract with appointment and contact data |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Services/ReminderSchedulerService.cs | Queue per-appointment reminder jobs using configuration/defaults |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/SmsDeliveryService.cs | Add 3-attempt exponential backoff and terminal failure hooks |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationLogService.cs | Persist attempt count and final failed status for staff visibility |
| MODIFY | src/PropelIQ.Api/Program.cs | Register reminder services and Hangfire recurring/scheduled job wiring |

## Implementation Plan
1. Implement reminder interval resolution from ReminderConfiguration with deterministic default fallback intervals.
2. Add scheduling orchestration to create reminder jobs for confirmed appointments only.
3. Add high-risk branch to append extra reminder windows for `NoShowRiskLevel = High`.
4. Build standardized reminder payload composer for SMS/email fields and action links.
5. Add execution-time appointment status guard so cancelled appointments are skipped silently.
6. Add missing-phone branch that skips SMS and continues email-only without raising errors.
7. Implement SMS retry policy (3 attempts with exponential backoff) and NotificationLog terminal failure writes.
8. Sequential execution checklist:
   - Add resolver and dispatch contracts.
   - Wire scheduler and high-risk branching.
   - Add message composition and status guards.
   - Add retry policy and failure logging.
   - Validate dispatch windows and skip behavior.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── spec.md
│       │   └── figma_spec.md
│       └── tasks/
│           └── EP-004/
│               └── us_027/
│                   └── us_027.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes appointment confirmation and risk-level data are persisted and available to reminder scheduling.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Reminders/Jobs/AppointmentReminderDispatchJob.cs | Add Hangfire reminder dispatch execution job |
| CREATE | src/PropelIQ.Api/Modules/Reminders/Services/ReminderScheduleResolver.cs | Resolve intervals from configuration with defaults |
| CREATE | src/PropelIQ.Api/Modules/Reminders/Services/ReminderMessageComposer.cs | Generate SMS/email reminder message content |
| CREATE | src/PropelIQ.Api/Modules/Reminders/Models/ReminderDispatchContext.cs | Define reminder dispatch payload/context |
| MODIFY | src/PropelIQ.Api/Modules/Appointments/Services/ReminderSchedulerService.cs | Queue standard and high-risk reminder jobs |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/SmsDeliveryService.cs | Add retry strategy and failure callback |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationLogService.cs | Store failed status and attempt count |
| MODIFY | src/PropelIQ.Api/Program.cs | Register and schedule reminder orchestration services |

## External References
- https://docs.hangfire.io/en/latest/background-methods/sending-emails.html
- https://learn.microsoft.com/dotnet/core/extensions/exponential-backoff
- https://learn.microsoft.com/ef/core/saving/basic

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Confirmed appointments schedule both SMS and email reminders at configured intervals
- [ ] Reminder content contains required date/time/type/cancellation and email reschedule links
- [ ] High-risk appointments receive additional reminder schedules
- [ ] Cancelled appointments are skipped at execution time without dispatch or errors
- [ ] Missing phone number results in email-only reminder flow without failure
- [ ] SMS failures retry up to 3 attempts with exponential backoff
- [ ] Final SMS failure writes NotificationLog with `Status = Failed` and `AttemptCount = 3`

## Implementation Checklist
- [ ] Add reminder configuration resolver with default fallback intervals
- [ ] Implement per-appointment reminder scheduling for confirmed status
- [ ] Add high-risk additional reminder window scheduling
- [ ] Implement reminder message composer with required action links
- [ ] Add execution-time cancellation guard and silent skip behavior
- [ ] Add missing-phone conditional path for email-only dispatch
- [ ] Implement SMS retry and terminal NotificationLog failure persistence
- [ ] Build and verify end-to-end reminder scheduling pipeline
