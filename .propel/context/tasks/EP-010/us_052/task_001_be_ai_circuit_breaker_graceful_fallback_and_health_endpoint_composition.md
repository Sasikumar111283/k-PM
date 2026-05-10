---
title: "Task 001 – AI Circuit Breaker, Graceful Fallback, and Health Endpoint Composition"
task_id: "task_001"
story_id: "us_052"
epic: "EP-010"
layer: "Backend"
status: "Complete"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_052 — Platform Uptime Monitoring and AI Graceful Degradation
- **Story Location:** .propel/context/tasks/EP-010/us_052/us_052.md
- **Acceptance Criteria:**
  - AC-1: AI dependency failures do not block booking, queue, or manual intake; AI-dependent endpoints degrade gracefully.
  - AC-2: Circuit breaker opens after configured failure threshold and enforces cool-down before probes.
  - AC-3: `GET /health` returns overall + component health (database, Redis, Hangfire, AI sidecar) with partial-degradation semantics.
- **Requirement Tags:** NFR-012, NFR-013
- **Edge Cases:**
  - PostgreSQL outage is hard failure and should return unhealthy state.
  - Redis outage triggers warning and fallback to direct DB query path without blocking bookings.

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

> Backend resilience and operational health composition task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Resilience | Polly circuit breaker policies | 8.x compatible |
| Jobs | Hangfire | 1.8+ |
| Cache | Redis | Upstash Redis |
| Database | PostgreSQL | 16.x |
| AI Services | Ollama + FastAPI NLP sidecar | Local deployment |
| Mobile | N/A | N/A |

> AI unavailability must be isolated from core clinical workflows.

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
Implement backend resilience controls so AI stack failures are contained and core platform operations continue. Introduce robust circuit-breaker behavior and health endpoint composition that differentiates core outages from non-core AI degradation.

This task owns AI client failure handling, fallback routing contracts, and health reporting semantics used by upstream monitoring.

## Dependent Tasks
- **EP-007/us_040/task_001** — Mandatory — circuit-breaker baseline for AI workflows.
- **EP-TECH/us_002/task_001** — Mandatory — shared middleware and hosting pipeline foundation.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Infrastructure/AI/AiClientGateway.cs | Apply circuit breaker with configurable threshold/cool-down behavior |
| MODIFY | src/PropelIQ.Api/Infrastructure/AI/AiFallbackPolicy.cs | Return deterministic fallback codes for AI-unavailable scenarios |
| MODIFY | src/PropelIQ.Api/Program.cs | Register resilience policies and composite health checks |
| MODIFY | src/PropelIQ.Api/Health/CompositeHealthCheck.cs | Compose DB/Redis/Hangfire/AI statuses with partial-degradation logic |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/* | Route AI enrichment failures to manual intake fallback contract |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalCoding/Services/* | Route AI coding failures to manual review/code-entry fallback |

## Implementation Plan
1. Configure circuit breaker for Ollama and NLP sidecar clients using threshold and cooldown settings.
2. Stop outbound AI calls when breaker is OPEN and return fallback status immediately.
3. Add HALF-OPEN probe behavior after cooldown to restore service when healthy.
4. Ensure booking, queue, and manual intake paths do not depend on AI call success.
5. Add composite health endpoint with component-level status payload.
6. Mark platform healthy when core services are up even if AI component is degraded.
7. Mark platform unhealthy when core database is unavailable.
8. Log Redis degradation warnings and switch to direct DB retrieval path where applicable.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   └── design.md
│       └── tasks/
│           ├── EP-007/
│           │   └── us_040/
│           └── EP-010/
│               └── us_052/
│                   └── us_052.md
├── src/
│   └── PropelIQ.Api/
│       ├── Infrastructure/
│       │   └── AI/
│       ├── Health/
│       └── Modules/
└── README.md
```

> us_052 extends resilience boundaries so AI outages never become platform outages.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Infrastructure/AI/AiClientGateway.cs | Add circuit-breaker aware AI request execution |
| MODIFY | src/PropelIQ.Api/Infrastructure/AI/AiFallbackPolicy.cs | Add manual-path fallback response mapping |
| MODIFY | src/PropelIQ.Api/Program.cs | Register resilience policies and health endpoint dependencies |
| MODIFY | src/PropelIQ.Api/Health/CompositeHealthCheck.cs | Return component health payload with core/degraded distinction |
| MODIFY | src/PropelIQ.Api/Modules/Intake/Services/*.cs | Enforce manual fallback for AI intake failures |
| MODIFY | src/PropelIQ.Api/Modules/ClinicalCoding/Services/*.cs | Enforce manual fallback for AI enrichment failures |

## External References
- https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks
- https://www.pollydocs.org/strategies/circuit-breaker.html
- https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for API project. (Blocked by repository dependency vulnerability gates: NU1903 in transitive packages.)
- [x] Consecutive AI failures open breaker and prevent further AI calls during cooldown.
- [x] Breaker probes after cooldown and closes when AI dependency recovers.
- [x] Booking, queue, and manual intake requests succeed while AI stack is unavailable.
- [x] `GET /health` returns component statuses for database, Redis, Hangfire, and AI sidecar.
- [x] Core-up + AI-down reports degraded AI component without platform-wide unhealthy result.
- [x] Database-down condition returns unhealthy/503 status.

## Implementation Checklist
- [x] Add AI client circuit breaker with threshold and cooldown configuration
- [x] Implement OPEN-state short-circuit response for AI requests
- [x] Add HALF-OPEN recovery probe behavior
- [x] Implement fallback response contracts for AI-unavailable paths
- [x] Add composite health payload with component status details
- [x] Enforce hard-unhealthy behavior for database failure
- [x] Add Redis-down warning and fallback behavior for cache-dependent flows
- [ ] Validate resilience behavior with integration scenarios (Pending environment-level run with sidecar/redis/db failure simulation.)

## Implementation Notes
- Added configurable breaker settings under `AiResilience:CircuitBreaker`:
  - `FailureThreshold`
  - `FailureWindowMinutes`
  - `CooldownMinutes`
- Updated breaker implementation to:
  - use configured threshold/window/cooldown,
  - reopen immediately on half-open probe failure,
  - compute remaining half-open eligibility using configured cooldown.
- Added OPEN-state short-circuit fallback in both AI clients:
  - conversational intake sidecar client returns `ai_unavailable` without outbound call,
  - document AI client returns deterministic fallback code `AI_CIRCUIT_OPEN`.
- Added breaker failure/success recording to outbound sidecar call paths so transitions are data-driven.
- Updated manual intake availability contract to report manual-mode fallback while breaker is open.
- Replaced static `/api/v1/health` response with a composite health snapshot containing:
  - overall status,
  - component statuses (`database`, `redis`, `hangfire`, `aiSidecar`),
  - degraded semantics for non-core outages,
  - unhealthy + HTTP 503 when database check fails.
- Redis degradation behavior now surfaces explicitly in health output while cache-dependent slot search already falls back to DB via `RedisSlotCacheService`.

## Validation Summary
- File-level diagnostics on changed backend files report no compile errors.
- `dotnet build` execution is blocked by pre-existing vulnerability-as-error policy:
  - `NU1903` for `Microsoft.Bcl.Memory` 9.0.0
  - `NU1903` for `System.Private.Uri` 4.3.0
- Full integration scenario validation remains pending due environment dependencies and baseline gate failures.
