---
title: "Task 001 – Insurance Pre-Check Lookup Contract and Booking Persistence"
task_id: "task_001"
story_id: "us_020"
epic: "EP-002"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 6
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_020 — Soft Insurance Pre-Check During Booking
- **Story Location:** .propel/context/tasks/EP-002/us_020/us_020.md
- **Acceptance Criteria:**
  - AC-1: Insurance pre-check performs case-insensitive lookup against `InsuranceRecords` and returns `Verified`, `Unverified`, or `Not Found`.
  - AC-2: API response includes soft-check disclaimer semantics and never blocks booking flow.
  - AC-3: Persisted pre-check result is available to staff appointment detail consumers.
  - AC-4: Blank insurance input is accepted and persisted as `Not Provided`.
- **Requirement Tags:** FR-027, FR-028, UC-007
- **Edge Cases:**
  - Prefix matches use exact-match-first, then alphabetical first prefix match fallback.
  - Lookup timeout beyond 2 seconds maps to `Check Unavailable` while booking still proceeds.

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

> Backend validation, lookup, and persistence task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog | 3.x |
| Consumer | React SPA + Staff UI | 18.x |

> Reuse booking contract and appointment persistence flow from EP-002/us_019.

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
Implement insurance soft pre-check backend logic for the booking flow, including deterministic status mapping, non-blocking timeout behavior, and appointment-level persistence. The API must return enough metadata for patient and staff UIs to display consistent result labels and the mandatory disclaimer.

This task owns lookup rules, timeout handling, and booking data persistence. UI form handling and display behavior are covered in task_002.

## Dependent Tasks
- **EP-DATA-II/us_011** — Mandatory — seeded `InsuranceRecords` dataset.
- **EP-002/us_019/task_001** — Mandatory — booking API baseline and appointment persistence.
- **EP-TECH/us_004/task_001** — Mandatory — authenticated access and role enforcement.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Controllers/BookingController.cs | Add insurance pre-check invocation and response projection |
| CREATE | src/PropelIQ.Api/Modules/Insurance/Models/InsurancePreCheckRequest.cs | Define provider/member input contract |
| CREATE | src/PropelIQ.Api/Modules/Insurance/Models/InsurancePreCheckResult.cs | Define deterministic status/disclaimer payload |
| CREATE | src/PropelIQ.Api/Modules/Insurance/Services/InsurancePreCheckService.cs | Implement case-insensitive exact/prefix matching and timeout mapping |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/BookingService.cs | Persist `InsurancePreCheckResult` including `Not Provided` and `Check Unavailable` |
| MODIFY | src/PropelIQ.Api/Modules/Staff/Services/AppointmentDetailService.cs | Surface insurance pre-check status/disclaimer in SCR-016 payload |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/Configurations/AppointmentConfiguration.cs | Map pre-check enum/value field constraints |
| MODIFY | src/PropelIQ.Api/Program.cs | Register insurance pre-check service and timeout settings |

## Implementation Plan
1. Add insurance pre-check request/result contracts with explicit status values and disclaimer text field.
2. Implement lookup logic with case-insensitive exact match first, then prefix fallback and deterministic ordering.
3. Enforce 2-second query timeout; map timeout to `Check Unavailable` without failing booking.
4. Support blank provider/member input by persisting `Not Provided` and skipping lookup.
5. Integrate pre-check execution into booking flow while keeping booking confirmation non-blocking.
6. Persist pre-check result on appointment and expose it in staff appointment detail response.
7. Add structured logs for timeout and ambiguous matches without logging sensitive raw identifiers.
8. Sequential execution checklist:
   - Add contracts and enum/value definitions.
   - Implement lookup and timeout behavior.
   - Integrate booking persistence and staff read path.
   - Add logging and response mapping.
   - Validate no-blocking behavior for all status outcomes.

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
│               ├── us_019/
│               │   ├── task_001_be_booking_atomicity_preferred_slot_risk.md
│               │   └── task_002_fe_booking_flow_conflict_recovery_confirmation.md
│               └── us_020/
│                   └── us_020.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes booking confirmation contract from us_019 is already available for extension.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Controllers/BookingController.cs | Extend booking endpoint with insurance pre-check output fields |
| CREATE | src/PropelIQ.Api/Modules/Insurance/Models/InsurancePreCheckRequest.cs | Define insurance lookup request DTO |
| CREATE | src/PropelIQ.Api/Modules/Insurance/Models/InsurancePreCheckResult.cs | Define result DTO with status and disclaimer |
| CREATE | src/PropelIQ.Api/Modules/Insurance/Services/InsurancePreCheckService.cs | Implement lookup and timeout orchestration |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/BookingService.cs | Persist pre-check result on appointment creation |
| MODIFY | src/PropelIQ.Api/Modules/Staff/Services/AppointmentDetailService.cs | Return insurance result in staff appointment detail payload |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/Configurations/AppointmentConfiguration.cs | Configure pre-check persistence columns/enums |
| MODIFY | src/PropelIQ.Api/Program.cs | Register insurance pre-check service/settings |

## External References
- https://learn.microsoft.com/ef/core/querying/
- https://learn.microsoft.com/aspnet/core/web-api/action-return-types
- https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Case-insensitive exact lookup returns deterministic `Verified/Unverified/Not Found` status
- [ ] Prefix fallback uses alphabetical-first deterministic match behavior
- [ ] Insurance lookup timeout beyond 2 seconds maps to `Check Unavailable` and booking still succeeds
- [ ] Blank insurance fields persist `Not Provided` and do not block booking
- [ ] Staff appointment detail payload includes insurance status with soft-check disclaimer
- [ ] Logs capture timeout and fallback behavior without exposing sensitive data

## Implementation Checklist
- [ ] Add insurance pre-check request and response contracts
- [ ] Implement exact-first and prefix-fallback lookup logic
- [ ] Implement 2-second timeout handling with `Check Unavailable` mapping
- [ ] Integrate non-blocking pre-check execution into booking flow
- [ ] Persist `InsurancePreCheckResult` including `Not Provided`
- [ ] Expose insurance result and disclaimer for staff appointment detail
- [ ] Add safe structured logging for lookup outcomes
- [ ] Build and verify endpoint behavior
