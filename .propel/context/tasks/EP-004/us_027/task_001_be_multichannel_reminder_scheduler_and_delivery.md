---
title: "Task 001 – Multi-Channel Reminder Scheduler and Delivery Orchestration"
task_id: "task_001"
story_id: "us_027"
epic: "EP-004"
layer: "Backend"
status: "Completed"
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
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/ReminderSchedulingService.cs | Resolve default/configured intervals, confirmed-only scheduling, high-risk extra windows |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Execution-time status guard, required reminder content links, SMS missing-phone skip path |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Adapters/TextBeltSmsAdapter.cs | 3-attempt retry integration via NotificationRetryPolicy (no new changes needed) |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Adapters/TwilioSmsAdapter.cs | 3-attempt retry integration via NotificationRetryPolicy (no new changes needed) |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Policies/NotificationRetryPolicy.cs | Exponential backoff retry policy (1s, 2s) and max 3 attempts |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Jobs/HighRiskReminderDispatchJob.cs | Hangfire reminder execution entry point already wired |
| VERIFY | src/PropelIQ.Api/Program.cs | Notification services and Hangfire wiring already present |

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
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/ReminderSchedulingService.cs | Resolve configured intervals to baseline dual-channel reminders and 72h/24h fallback email schedule |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Add cancellation/recheck guard, reminder action links, and missing-phone SMS skip behavior |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Adapters/TextBeltSmsAdapter.cs | Confirm retry behavior and terminal failure return metadata |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Adapters/TwilioSmsAdapter.cs | Confirm retry behavior and terminal failure return metadata |
| VERIFY | src/PropelIQ.Api/Modules/Notifications/Policies/NotificationRetryPolicy.cs | Confirm exponential backoff for up to 3 attempts |
| VERIFY | src/PropelIQ.Api/Program.cs | Confirm reminder/notification DI + Hangfire wiring |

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
- [x] dotnet build succeeds for src/PropelIQ.Api
- [x] Confirmed appointments schedule both SMS and email reminders at configured intervals
- [x] Reminder content contains required date/time/type/cancellation and email reschedule links
- [x] High-risk appointments receive additional reminder schedules
- [x] Cancelled appointments are skipped at execution time without dispatch or errors
- [x] Missing phone number results in email-only reminder flow without failure
- [x] SMS failures retry up to 3 attempts with exponential backoff
- [x] Final SMS failure writes NotificationLog with `Status = Failed` and `AttemptCount = 3`

## Implementation Checklist
- [x] Add reminder configuration resolver with default fallback intervals
- [x] Implement per-appointment reminder scheduling for confirmed status
- [x] Add high-risk additional reminder window scheduling
- [x] Implement reminder message composer with required action links
- [x] Add execution-time cancellation guard and silent skip behavior
- [x] Add missing-phone conditional path for email-only dispatch
- [x] Implement SMS retry and terminal NotificationLog failure persistence
- [x] Build and verify end-to-end reminder scheduling pipeline
