---
title: "Task 001 – AI Circuit Breaker State Machine and Queue Pause/Resume"
task_id: "task_001"
story_id: "us_040"
epic: "EP-007"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_040 — AI Pipeline Circuit Breaker and Manual Fallback
- **Story Location:** .propel/context/tasks/EP-007/us_040/us_040.md
- **Acceptance Criteria:**
  - AC-1: Circuit opens after 3 consecutive AI pipeline failures within 5 minutes, pauses processing, and activates manual coding mode.
  - AC-3: New uploads remain queued (`ProcessingStatus = Queued`) while circuit is open; no document loss.
  - AC-4: After 10 minutes open state, successful health check triggers half-open probe and conditional close/reopen behavior.
- **Requirement Tags:** AIR-O02, NFR-017
- **Edge Cases:**
  - Circuit state survives application restart via PostgreSQL-backed state storage.
  - Persistent operational alerts remain active until explicit acknowledgement and are logged at ERROR level.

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

> Backend circuit breaker orchestration task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Jobs | Hangfire | 1.8+ |
| Health Checks | ASP.NET Core health checks + sidecar probe | .NET 8 |
| Observability | Serilog + operational metrics | 3.x |
| Security | Internal-only endpoint policy | AIR-S01 |
| Mobile | N/A | N/A |

> Circuit state transitions must be deterministic and persisted so worker behavior remains consistent across restarts and scale-out instances.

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
Implement a persisted circuit breaker for the AI clinical pipeline so repeated failures open the circuit, pause automatic processing, and force manual coding fallback without dropping queued documents. The system must support open, half-open, and closed transitions with probe-based recovery and must persist breaker state and alert state in PostgreSQL to survive restarts.

This task owns breaker state machine logic, queue gating, health-probe recovery, persistent state storage, and operational alert lifecycle.

## Dependent Tasks
- **EP-006/us_035/task_002** — Mandatory — baseline AI processing pipeline integration.
- **EP-007/us_039/task_001** — Recommended — conflict detection pipeline participation in breaker logic.
- **EP-DATA-I/us_008** — Mandatory — `ClinicalDocument` queue status persistence.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Services/AiCircuitBreakerService.cs | Circuit state machine and transition logic |
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Models/AiCircuitStateDto.cs | Persisted state and alert metadata contract |
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Services/AiPipelineHealthProbeService.cs | Sidecar/conflict pipeline health probing and half-open test execution |
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Controllers/AiCircuitController.cs | Read/reset/acknowledge circuit and alert endpoints |
| CREATE | src/PropelIQ.Api/Infrastructure/Persistence/Entities/AiPipelineHealthState.cs | PostgreSQL entity for durable breaker state |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Jobs/ClinicalDocumentProcessingJob.cs | Gate processing when circuit is open |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Keep new documents queued during open state |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Map circuit health table and indexes |
| MODIFY | src/PropelIQ.Api/Program.cs | Register circuit breaker services, probes, and routes |

## Implementation Plan
1. Add persisted breaker state table tracking current state, failure streak, last transition, and alert acknowledgment.
2. Increment failure streak on eligible pipeline failures and open circuit at `3 failures / 5 minutes` threshold.
3. Gate document-processing workers when circuit is open while retaining queued documents unchanged.
4. Emit persistent operational alert state and ERROR-level logs on open transition.
5. Start 10-minute open-state timer and run health probe for half-open eligibility.
6. Process exactly one probe document in half-open mode; close on success or reopen on failure.
7. Provide manual reset endpoint for operational intervention with audit trail.
8. Reload persisted state on startup so breaker behavior resumes correctly after restart.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── design.md
│       │   ├── figma_spec.md
│       │   ├── models.md
│       │   └── spec.md
│       └── tasks/
│           └── EP-007/
│               └── us_040/
│                   └── us_040.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes staff-facing UI indicators consume circuit state via APIs and do not infer resilience state client-side.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Services/AiCircuitBreakerService.cs | Add circuit breaker state machine service |
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Models/AiCircuitStateDto.cs | Define circuit state and alert contract |
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Services/AiPipelineHealthProbeService.cs | Add half-open probe and health-check logic |
| CREATE | src/PropelIQ.Api/Modules/AiResilience/Controllers/AiCircuitController.cs | Add circuit state and reset endpoints |
| CREATE | src/PropelIQ.Api/Infrastructure/Persistence/Entities/AiPipelineHealthState.cs | Persist breaker state in PostgreSQL |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Jobs/ClinicalDocumentProcessingJob.cs | Pause processing when circuit is open |
| MODIFY | src/PropelIQ.Api/Modules/Documents/Services/ClinicalDocumentService.cs | Retain uploads in queued status during open state |
| MODIFY | src/PropelIQ.Api/Infrastructure/Persistence/PropelIqDbContext.cs | Register breaker state mappings |
| MODIFY | src/PropelIQ.Api/Program.cs | Wire resilience services and APIs |

## External References
- https://learn.microsoft.com/azure/architecture/patterns/circuit-breaker
- https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks
- https://www.hangfire.io/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] 3 failures within 5 minutes opens circuit and pauses processing workers
- [ ] New uploads remain `Queued` and are not discarded while open
- [ ] Circuit state is restored after application restart from PostgreSQL state table
- [ ] Open-state alert remains active until explicit acknowledgment/reset
- [ ] After 10 minutes, successful probe closes circuit and resumes processing
- [ ] Failed half-open probe reopens circuit and keeps processing paused

## Implementation Checklist
- [ ] Add persisted circuit state entity and mappings
- [ ] Implement 3-failure threshold and open transition logic
- [ ] Gate worker execution during open circuit state
- [ ] Implement 10-minute half-open probe behavior
- [ ] Implement manual reset and alert acknowledgment API
- [ ] Persist and restore breaker state across restarts
- [ ] Add ERROR-level operational logging for open events
- [ ] Build and verify circuit transitions end to end
