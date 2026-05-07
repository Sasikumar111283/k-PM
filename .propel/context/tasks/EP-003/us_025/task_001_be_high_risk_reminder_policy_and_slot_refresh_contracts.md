---
title: "Task 001 – High-Risk Reminder Policy and Slot Refresh Contracts"
task_id: "task_001"
story_id: "us_025"
epic: "EP-003"
layer: "Backend"
status: "Not Started"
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
| MODIFY | src/PropelIQ.Api/Modules/Reminders/Services/ReminderSchedulingService.cs | Add high-risk extra reminder scheduling policy |
| MODIFY | src/PropelIQ.Api/Modules/Reminders/Jobs/ReminderDispatchJob.cs | Add high-risk job dispatch variants and fallback behavior |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Handle SMS quota fallback to email for extra reminders |
| MODIFY | src/PropelIQ.Api/Modules/Staff/Services/StaffDashboardQueryService.cs | Return deterministic risk presentation values including `Pending` |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotAvailabilityCacheService.cs | Emit staff-refresh-safe invalidation markers |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Models/NotificationLogEntry.cs | Capture extra reminder attempt metadata |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Persist reminder-attempt and risk output fields |
| MODIFY | src/PropelIQ.Api/Program.cs | Register reminder policy settings and job wiring |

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
| MODIFY | src/PropelIQ.Api/Modules/Reminders/Services/ReminderSchedulingService.cs | Add extra reminder schedule generation for high-risk appointments |
| MODIFY | src/PropelIQ.Api/Modules/Reminders/Jobs/ReminderDispatchJob.cs | Dispatch additional high-risk reminder attempts |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Add SMS quota fallback to email-only path |
| MODIFY | src/PropelIQ.Api/Modules/Staff/Services/StaffDashboardQueryService.cs | Return consistent risk state values including `Pending` |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotAvailabilityCacheService.cs | Expose staff-consumable refresh markers |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Models/NotificationLogEntry.cs | Add metadata for high-risk extra reminders |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Persist changed reminder and risk fields |
| MODIFY | src/PropelIQ.Api/Program.cs | Register high-risk reminder policy options |

## External References
- https://docs.hangfire.io/en/latest/background-methods/performing-recurrent-tasks.html
- https://learn.microsoft.com/aspnet/core/performance/caching/distributed
- https://learn.microsoft.com/ef/core/modeling/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] High-risk appointments schedule additional reminder attempts beyond baseline policy
- [ ] Extra reminder attempts are persisted in `NotificationLog`
- [ ] SMS quota errors trigger warning logs and email-only fallback for extra attempts
- [ ] Null risk level is returned as `Pending` for staff consumers
- [ ] Slot changes propagate invalidation signals consumable within staff refresh interval
- [ ] Booking and scoring flows remain non-blocking when reminder fallback occurs

## Implementation Checklist
- [ ] Add high-risk reminder scheduling policy extension
- [ ] Add extra reminder dispatch paths for high-risk appointments
- [ ] Persist additional reminder attempts in notification log
- [ ] Implement SMS quota fallback to email-only with warning logs
- [ ] Return deterministic risk states including `Pending`
- [ ] Integrate staff-facing slot refresh contract updates
- [ ] Validate reminder policy and fallback behavior end-to-end
- [ ] Build and verify backend behavior
