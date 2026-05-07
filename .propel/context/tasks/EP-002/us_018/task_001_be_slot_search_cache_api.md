---
title: "Task 001 – Slot Search API with Redis Cache, TTL, and Invalidation"
task_id: "task_001"
story_id: "us_018"
epic: "EP-002"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 7
created: "2026-05-06"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_018 — Real-Time Slot Search with Redis-Cached Availability
- **Story Location:** .propel/context/tasks/EP-002/us_018/us_018.md
- **Acceptance Criteria:**
  - AC-1: Date-range slot search returns available slots with start, end, and appointment type within p95 target.
  - AC-2: Fresh cache (`<=30s`) serves results without DB query.
  - AC-3: Cache invalidation on booking events removes newly-booked slots within 30s freshness window.
  - AC-4: Empty result returns deterministic contract used for no-slot message and waitlist CTA.
- **Requirement Tags:** FR-009, NFR-001, NFR-020, TR-004
- **Edge Cases:**
  - Redis outage falls back to direct DB query and logs warning without blocking booking flow.
  - Date range >90 days returns validation error requiring narrower range.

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

> Backend API and cache orchestration task only.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16 |
| Cache | Upstash Redis | Redis 7.x |
| Auth | ASP.NET Core Identity + JWT | .NET 8 |
| Observability | Serilog | 3.x |
| Frontend Consumer | React SPA | 18.x |

> Reuse appointment entity model and booking flow foundations from EP-DATA-I/us_007 and existing auth middleware from EP-TECH/us_004.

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
Implement authenticated slot-search endpoint with Redis-backed availability caching (30-second TTL), cache fallback, and booking-triggered invalidation. The endpoint must enforce the 90-day date-range limit and return a normalized payload for both non-empty and empty result sets.

This task owns backend behavior and performance/caching contracts. UI presentation is covered by task_002.

## Dependent Tasks
- **EP-TECH/us_004/task_001** — Mandatory — JWT authentication for patient access.
- **EP-DATA-I/us_007** — Mandatory — AppointmentSlot schema and indexes.
- **EP-TECH/us_003** — Mandatory — Upstash Redis client configuration.
- **EP-002 booking story** — Recommended — booking write path used for cache invalidation hook.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Controllers/SlotSearchController.cs | Add date-range slot search endpoint |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/SlotSearchRequest.cs | Date-range search request contract |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/SlotSearchResponse.cs | Slot list and empty-state response payload |
| CREATE | src/PropelIQ.Api/Modules/Booking/Services/SlotAvailabilityCacheService.cs | Redis read/write TTL and fallback orchestration |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotSearchService.cs | DB query and projection logic for available slots |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/BookingService.cs | Trigger cache invalidation after successful booking |
| MODIFY | src/PropelIQ.Api/Infrastructure/Cache/RedisClientFactory.cs | Ensure scoped cache key strategy and resilience settings |
| MODIFY | src/PropelIQ.Api/Program.cs | Register services and cache settings |

## Implementation Plan
1. Add authenticated `GET/POST` slot-search endpoint accepting date range and appointment type filters.
2. Validate date-range constraints and reject ranges beyond 90 days with field-specific response.
3. Implement Redis cache read with 30-second TTL keying by filter combination and user-safe query parameters.
4. On cache miss/unavailable cache, query DB for available slots and hydrate cache with serialized payload.
5. Emit Serilog warning on cache failures while returning DB results to keep flow operational.
6. Invalidate affected cache keys after booking confirmation to remove newly-booked slots promptly.
7. Return normalized empty-list response including metadata for waitlist CTA trigger in UI.
8. Sequential execution checklist:
   - Implement contracts and validation.
   - Add cache read/write/fallback logic.
   - Add booking-event invalidation path.
   - Add observability and response normalization.
   - Validate p95 behavior through profiling/load checks.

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
│               └── us_018/
│                   └── us_018.md
├── BRD - Appointment Booking and Clinical Intell-platform.md
└── README.md
```

> Assumes backend project structure exists from foundational epics and this story extends booking modules.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Modules/Booking/Controllers/SlotSearchController.cs | Add endpoint and response mapping for slot search |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/SlotSearchRequest.cs | Define date-range and filter request model |
| CREATE | src/PropelIQ.Api/Modules/Booking/Models/SlotSearchResponse.cs | Define normalized slot-search response payload |
| CREATE | src/PropelIQ.Api/Modules/Booking/Services/SlotAvailabilityCacheService.cs | Encapsulate Redis TTL/cache fallback behavior |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/SlotSearchService.cs | Implement DB search for available slots |
| MODIFY | src/PropelIQ.Api/Modules/Booking/Services/BookingService.cs | Invalidate cache after slot booking events |
| MODIFY | src/PropelIQ.Api/Infrastructure/Cache/RedisClientFactory.cs | Tune resilience and keying strategy support |
| MODIFY | src/PropelIQ.Api/Program.cs | Register cache/search services and config |

## External References
- https://learn.microsoft.com/aspnet/core/performance/caching/distributed
- https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- https://redis.io/docs/latest/develop/use/patterns/cache-aside/

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] dotnet build succeeds for src/PropelIQ.Api
- [ ] Slot search returns available slots for valid date ranges
- [ ] Fresh cache results are served without DB query
- [ ] Redis outage falls back to DB query and logs warning
- [ ] Booking event invalidates slot cache and removes booked slot from subsequent searches
- [ ] Date ranges over 90 days are rejected with clear validation message
- [ ] Empty results return consistent response contract for waitlist CTA

## Implementation Checklist
- [ ] Add slot search request/response contracts
- [ ] Implement date-range validation and auth checks
- [ ] Implement Redis cache-aside flow with 30-second TTL
- [ ] Implement DB fallback and warning logging for cache failures
- [ ] Invalidate relevant cache keys on booking changes
- [ ] Return normalized empty-result metadata for UI waitlist path
- [ ] Validate response-time target path with profiling
- [ ] Build and verify API behavior
