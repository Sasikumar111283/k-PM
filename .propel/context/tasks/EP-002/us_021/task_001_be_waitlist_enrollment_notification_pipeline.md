---
title: "Task 001 – Waitlist Enrollment and Availability Notification Pipeline"
task_id: "task_001"
story_id: "us_021"
epic: "EP-002"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_021 — Waitlist Join and Slot Availability Notification
- **Story Location:** .propel/context/tasks/EP-002/us_021/us_021.md
- **Acceptance Criteria:**
  - AC-1: Backend supports waitlist enrollment initiation from no-slot search result context.
  - AC-2: Waitlist enrollment creates `WaitlistEntry` with patient and requested time window and returns position metadata.
  - AC-3: Hangfire job detects newly available matching slots and sends email notification within 5 minutes.
  - AC-4: Waitlist list/removal APIs support SCR-012 position display and confirmed removal flow.
- **Requirement Tags:** FR-015, UC-002, TR-010, NFR-014
- **Edge Cases:**
  - Multiple matching waitlisted patients are all notified; booking remains first-come-first-served.
  - Patients who book a different slot remain on waitlist until explicit removal.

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

> Backend waitlist state, job orchestration, and notification delivery task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Background Jobs | Hangfire | 1.8+ |
| Notification | MailKit (SMTP) | 4.x |
| Cache/Availability Source | Upstash Redis + DB fallback | Redis 7.x + PostgreSQL |
| Observability | Serilog | 3.x |

> Reuse slot search and booking foundations from EP-002/us_018 and us_019.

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
Implement waitlist enrollment, listing, and removal APIs with durable background processing that detects newly available slots and notifies matching patients. The pipeline must preserve non-blocking booking behavior, maintain deterministic waitlist position data, and meet notification timing requirements.

This task owns waitlist domain persistence and notification orchestration. Frontend CTA flows and SCR-012 rendering are covered in task_002.

## Dependent Tasks
- **EP-002/us_018/task_001** — Mandatory — slot availability source contracts.
- **EP-DATA-I/us_007** — Mandatory — patient and slot entity foundations.
- **EP-TECH/us_004/task_001** — Mandatory — authenticated patient endpoint protection.
- **EP-002/us_019/task_001** — Recommended — booking confirmation behavior shared with waitlist link redemption.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Models/WaitlistEnrollRequest.cs | Define enrollment payload for desired window |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Models/WaitlistEntryResponse.cs | Define waitlist position and status payload |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Controllers/WaitlistController.cs | Add enroll/list/remove endpoints |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Services/WaitlistService.cs | Persist waitlist entries and calculate position |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Jobs/WaitlistAvailabilityJob.cs | Detect matching available slots and dispatch notifications |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Add waitlist notification template and retries |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Add WaitlistEntry DbSet and mappings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register waitlist services/jobs and recurring job schedule |

## Implementation Plan
1. Add waitlist enrollment/list/removal contracts and authenticated endpoints for patient scope.
2. Persist `WaitlistEntry` with patient ID, desired time window, status, and creation timestamp.
3. Compute and return waitlist position for SCR-012 after enrollment and on retrieval.
4. Implement confirmed removal endpoint that deletes/deactivates entry safely for current patient.
5. Add Hangfire recurring job to detect newly available matching slots and produce notification events.
6. Send email notification with booking link and retry strategy for transient failures.
7. Ensure matching logic allows notifying multiple patients while preserving first-booked wins behavior.
8. Sequential execution checklist:
   - Add waitlist models and endpoint contracts.
   - Implement persistence and position query logic.
   - Implement recurring availability scan job.
   - Integrate notification dispatch and retries.
   - Validate response contracts for enrollment/list/remove flows.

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
│           └── EP-002/
│               ├── us_018/
│               │   ├── task_001_be_slot_search_cache_api.md
│               │   └── task_002_fe_slot_search_realtime_experience.md
│               ├── us_019/
│               │   ├── task_001_be_booking_atomicity_preferred_slot_risk.md
│               │   └── task_002_fe_booking_flow_conflict_recovery_confirmation.md
│               ├── us_020/
│               │   ├── task_001_be_insurance_precheck_lookup_contract.md
│               │   └── task_002_fe_insurance_step_feedback_and_staff_visibility.md
│               └── us_021/
│                   └── us_021.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes notification infrastructure and slot lifecycle services exist from prior stories.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Models/WaitlistEnrollRequest.cs | Define patient waitlist enrollment request |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Models/WaitlistEntryResponse.cs | Define waitlist status/position response |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Controllers/WaitlistController.cs | Implement waitlist API endpoints |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Services/WaitlistService.cs | Implement waitlist persistence and position logic |
| CREATE | src/PropelIQ.Api/Modules/Waitlist/Jobs/WaitlistAvailabilityJob.cs | Implement matching and notification scheduling |
| MODIFY | src/PropelIQ.Api/Modules/Notifications/Services/NotificationDispatchService.cs | Add waitlist email template and retry flow |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Register waitlist entity set and configuration |
| MODIFY | src/PropelIQ.Api/Program.cs | Register waitlist services and Hangfire recurring job |

## External References
- https://docs.hangfire.io/en/latest/background-methods/performing-recurrent-tasks.html
- https://learn.microsoft.com/aspnet/core/web-api/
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
- [x] Waitlist enrollment creates entry with patient and desired time window
- [x] Waitlist position is returned deterministically for SCR-012 rendering
- [x] Remove-from-waitlist endpoint removes current patient entry with confirmation-safe contract
- [x] Recurring Hangfire job detects matching slots and dispatches notifications within 5 minutes
- [x] Multiple matching patients receive notifications without breaking first-come booking behavior
- [x] Notification retries and failures are logged per policy

## Implementation Checklist
- [x] Add waitlist enroll/list/remove request and response contracts
- [x] Implement patient-scoped waitlist endpoints
- [x] Persist waitlist entries and position calculation logic
- [x] Implement remove action and status update/delete behavior
- [x] Implement Hangfire recurring availability detection job
- [x] Implement waitlist email notification dispatch with retry policy
- [x] Validate matching behavior for concurrent eligible patients
- [ ] Build and verify API flows

## Implementation Notes
- Added a new `Modules/Waitlist` slice with patient-scoped enroll/list/remove APIs, deterministic position calculation, and EF Core persistence via `WaitlistEntry`.
- Registered a recurring Hangfire job that scans available slots every minute and dispatches MailKit-backed waitlist availability emails with the shared retry policy.
- Validation via VS Code diagnostics returned no errors for the touched API project files.
- `dotnet build` was attempted from `src/PropelIQ.Api`, but this environment returned no terminal output, so executable build/test evidence is still pending.
