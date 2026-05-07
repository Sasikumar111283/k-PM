---
title: "Task 002 – Upstash Redis Integration + Cache Service with Graceful Fallback"
task_id: "task_002"
story_id: "us_003"
epic: "EP-TECH"
layer: "Backend"
status: "In Progress"
estimated_effort_hours: 4
created: "2026-05-06"
---

# Task - task_002

## Requirement Reference
- **User Story:** us_003 — PostgreSQL 16 + pgvector + Upstash Redis Configuration
- **Story Location:** .propel/context/tasks/EP-TECH/us_003/us_003.md
- **Acceptance Criteria:**
  - AC-3: When the backend starts with the Upstash Redis connection string configured as an environment variable, a test cache `SET`/`GET` round-trip completes successfully and the connection is logged at INFO level.
  - AC-4: When Redis becomes unavailable, the system falls back to direct database query and logs a WARNING — no unhandled exception is thrown.
- **Edge Cases:**
  - Upstash Redis free-tier daily quota exhausted → Cache operations fail gracefully; slot queries fall back to DB; Serilog emits WARNING per failed cache operation; booking flow is not disrupted.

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

> Backend infrastructure task — no user-facing UI involved.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend | ASP.NET Core | .NET 8 LTS |
| Language | C# | 12 |
| Cache Client | StackExchange.Redis | 2.x |
| Distributed Cache Abstraction | `Microsoft.Extensions.Caching.StackExchangeRedis` | 8.x |
| Cache Provider | Upstash Redis | Redis 7.x (free tier) |
| Logging | Serilog | 3.x |
| Mobile | N/A | — |
| AI/ML | N/A | — |

> `StackExchange.Redis` 2.x is the locked client version — it is the standard Redis client for .NET. `Microsoft.Extensions.Caching.StackExchangeRedis` provides the `IDistributedCache` abstraction layer used by the platform so future cache providers can be swapped without modifying call sites. Upstash Redis uses the standard Redis protocol — no Upstash-specific SDK is required.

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
Integrate Upstash Redis with the ASP.NET Core backend as the slot availability cache layer (NFR-002, NFR-020). The integration provides:

1. **`ISlotCacheService` interface** + **`RedisSlotCacheService` implementation** — the platform's typed cache abstraction for slot availability. Using an interface means the Redis implementation can be swapped for an in-memory stub in tests or a different cache provider in future without changing feature code.
2. **Graceful fallback** — when Redis is unavailable (connection refused, quota exceeded, timeout), `RedisSlotCacheService` catches the `RedisException`/`StackExchange.Redis.RedisConnectionException`, logs `WARNING` via Serilog, and returns `null` so the caller falls back to the database query. No exception propagates to the controller.
3. **Startup connection validation** — on application startup, a test `SET`/`GET` round-trip is performed and the result logged at INFO level, providing early visibility into Redis connectivity.
4. **Environment variable wiring** — the Redis connection string is read from `ConnectionStrings:RedisConnection` (environment variable override in production) — never committed to source.

**30-second TTL** is enforced as the maximum cache staleness per NFR-020 — slot availability entries expire automatically, and the booking flow invalidates relevant cache keys on any appointment state change.

## Dependent Tasks
- **us_002/task_001** — Foundational — `Program.cs` DI container must exist before cache services can be registered.
- **us_003/task_001** — Same-story — Connection string infrastructure (`appsettings.json` `ConnectionStrings` pattern) established in task_001 provides the pattern this task follows for the Redis connection string.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| CREATE | `src/PropelIQ.Api/Infrastructure/Cache/ISlotCacheService.cs` | Backend — Typed cache interface for slot availability |
| CREATE | `src/PropelIQ.Api/Infrastructure/Cache/RedisSlotCacheService.cs` | Backend — Redis implementation with graceful fallback |
| CREATE | `src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs` | Backend — Centralised cache key constants (no magic strings) |
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Backend — Add `StackExchange.Redis` + `Microsoft.Extensions.Caching.StackExchangeRedis` NuGet refs |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Backend — Register `IDistributedCache` with Redis; register `ISlotCacheService`; add startup Redis health check |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Backend — Add `ConnectionStrings:RedisConnection` placeholder |
| MODIFY | `src/PropelIQ.Api/appsettings.Development.json` | Backend — Add Upstash Redis connection string (placeholder URL) |
| MODIFY | `README.md` | Documentation — Upstash Redis free-tier setup, connection string format, environment variable override |

## Implementation Plan

1. **Add NuGet packages**
   ```bash
   cd src/PropelIQ.Api
   dotnet add package StackExchange.Redis --version 2.*
   dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis --version 8.*
   ```

2. **Define cache key constants (`CacheKeys.cs`)**
   Centralise all Redis key patterns to prevent magic strings across the codebase:
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs
   namespace PropelIQ.Api.Infrastructure.Cache;

   public static class CacheKeys
   {
       // Slot availability — TTL: 30 seconds (NFR-020)
       public static string SlotAvailability(DateOnly date, string providerId)
           => $"slots:availability:{date:yyyy-MM-dd}:{providerId}";

       // Waitlist count — TTL: 30 seconds
       public static string WaitlistCount(string slotId)
           => $"waitlist:count:{slotId}";
   }
   ```
   Additional key patterns are added in feature stories as new cache use cases emerge.

3. **Define `ISlotCacheService` interface**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Cache/ISlotCacheService.cs
   namespace PropelIQ.Api.Infrastructure.Cache;

   public interface ISlotCacheService
   {
       Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
       Task SetAsync(string key, string value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
       Task RemoveAsync(string key, CancellationToken cancellationToken = default);
   }
   ```
   The interface uses `string?` return type — `null` signals a cache miss or Redis unavailability. Callers MUST check for `null` and fall back to the database.

4. **Implement `RedisSlotCacheService` with graceful fallback**
   ```csharp
   // src/PropelIQ.Api/Infrastructure/Cache/RedisSlotCacheService.cs
   using Microsoft.Extensions.Caching.Distributed;
   using Microsoft.Extensions.Logging;
   using StackExchange.Redis;

   namespace PropelIQ.Api.Infrastructure.Cache;

   public class RedisSlotCacheService : ISlotCacheService
   {
       private static readonly TimeSpan DefaultTtl = TimeSpan.FromSeconds(30); // NFR-020
       private readonly IDistributedCache _cache;
       private readonly ILogger<RedisSlotCacheService> _logger;

       public RedisSlotCacheService(IDistributedCache cache, ILogger<RedisSlotCacheService> logger)
       {
           _cache = cache;
           _logger = logger;
       }

       public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
       {
           try
           {
               return await _cache.GetStringAsync(key, cancellationToken);
           }
           catch (Exception ex) when (ex is RedisException or RedisConnectionException or OperationCanceledException)
           {
               _logger.LogWarning(ex, "Redis GET failed for key '{Key}'. Falling back to database.", key);
               return null; // caller falls back to DB
           }
       }

       public async Task SetAsync(string key, string value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
       {
           try
           {
               var options = new DistributedCacheEntryOptions
               {
                   AbsoluteExpirationRelativeToNow = expiry ?? DefaultTtl
               };
               await _cache.SetStringAsync(key, value, options, cancellationToken);
           }
           catch (Exception ex) when (ex is RedisException or RedisConnectionException or OperationCanceledException)
           {
               _logger.LogWarning(ex, "Redis SET failed for key '{Key}'. Cache write skipped.", key);
               // Non-fatal — cache write failure does not block the caller
           }
       }

       public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
       {
           try
           {
               await _cache.RemoveAsync(key, cancellationToken);
           }
           catch (Exception ex) when (ex is RedisException or RedisConnectionException or OperationCanceledException)
           {
               _logger.LogWarning(ex, "Redis REMOVE failed for key '{Key}'. Cache invalidation skipped.", key);
           }
       }
   }
   ```
   The `when` clause on exception catches targets only Redis-specific and cancellation exceptions — other exception types (e.g., `ArgumentNullException`) propagate as programming errors.

5. **Register Redis and cache service in `Program.cs`**
   ```csharp
   var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection")
       ?? throw new InvalidOperationException("Connection string 'RedisConnection' not found.");

   builder.Services.AddStackExchangeRedisCache(options =>
   {
       options.Configuration = redisConnectionString;
       options.InstanceName = "PropelIQ:";  // namespace prefix for all keys
   });

   builder.Services.AddSingleton<ISlotCacheService, RedisSlotCacheService>();
   ```

6. **Add startup Redis connectivity validation**
   After `var app = builder.Build();`, add a startup probe that runs a `SET`/`GET` round-trip and logs the result. The probe failure is non-fatal (logs ERROR but does not abort startup):
   ```csharp
   // Startup Redis probe — validates connectivity; non-fatal on failure
   using (var scope = app.Services.CreateScope())
   {
       var cache = scope.ServiceProvider.GetRequiredService<ISlotCacheService>();
       var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
       var probeKey = "startup:redis:probe";
       await cache.SetAsync(probeKey, "ok", TimeSpan.FromSeconds(10));
       var probeResult = await cache.GetAsync(probeKey);
       if (probeResult == "ok")
           logger.LogInformation("Redis connectivity probe: SUCCESS. Cache is operational.");
       else
           logger.LogError("Redis connectivity probe: FAILED. Cache returned null. Check RedisConnection string.");
   }
   ```
   This satisfies AC-3 (connection logged at INFO level on success).

7. **Add connection strings to `appsettings`**
   `appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "",
       "RedisConnection": ""
     }
   }
   ```
   `appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=propeliq_dev;Username=propeliq_user;Password=PLACEHOLDER",
       "RedisConnection": "rediss://default:PLACEHOLDER@UPSTASH_HOST:PORT"
     }
   }
   ```
   Upstash Redis free-tier connection strings use the `rediss://` (TLS) scheme. The `StackExchange.Redis` client accepts this format directly.

8. **Document Upstash Redis setup in README**
   Add to the `## Database Setup` section:
   - Create a free Upstash Redis account at https://upstash.com
   - Create a Redis database (region: closest to IIS server)
   - Copy the **REST URL** and **Token** — but use the **Redis Connection String** (not REST URL) in `appsettings.Development.json`
   - Format: `rediss://default:<TOKEN>@<HOST>:<PORT>`
   - **Production**: Set `ConnectionStrings__RedisConnection` as a Windows environment variable or IIS environment variable (not in committed appsettings)

## Current Project State
```
PropelIQ_CK_AB/
├── src/
│   └── PropelIQ.Api/
│       ├── PropelIQ.Api.csproj       ← MODIFY: add Redis NuGet refs
│       ├── Program.cs                ← MODIFY: register Redis + ISlotCacheService + startup probe
│       ├── appsettings.json          ← MODIFY: add RedisConnection placeholder
│       ├── appsettings.Development.json  ← MODIFY: add Upstash connection string
│       ├── Infrastructure/
│       │   ├── Data/
│       │   │   └── PropelIQDbContext.cs  ← created by task_001
│       │   └── Logging/
│       └── Modules/
└── README.md
```

> `Infrastructure/Cache/` does not exist yet — this task creates it.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/PropelIQ.Api.csproj` | Add `StackExchange.Redis` 2.x and `Microsoft.Extensions.Caching.StackExchangeRedis` 8.x |
| CREATE | `src/PropelIQ.Api/Infrastructure/Cache/ISlotCacheService.cs` | Typed cache interface: GetAsync, SetAsync, RemoveAsync |
| CREATE | `src/PropelIQ.Api/Infrastructure/Cache/RedisSlotCacheService.cs` | Redis implementation with try/catch graceful fallback + WARNING log |
| CREATE | `src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs` | Cache key factory constants (SlotAvailability, WaitlistCount patterns) |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Register `AddStackExchangeRedisCache`, `ISlotCacheService` singleton, startup Redis probe |
| MODIFY | `src/PropelIQ.Api/appsettings.json` | Add `ConnectionStrings.RedisConnection` empty placeholder |
| MODIFY | `src/PropelIQ.Api/appsettings.Development.json` | Add Upstash `rediss://` connection string (placeholder credentials) |
| MODIFY | `README.md` | Add Upstash setup steps, connection string format, production environment variable override |

## External References
- [StackExchange.Redis — Getting started (.NET)](https://stackexchange.github.io/StackExchange.Redis/Basics)
- [Microsoft.Extensions.Caching.StackExchangeRedis — ASP.NET Core distributed cache](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/distributed?view=aspnetcore-8.0#distributed-redis-cache)
- [Upstash Redis — .NET connection guide](https://upstash.com/docs/redis/quickstarts/dotnet)
- [Upstash Redis — Free tier limits and quotas](https://upstash.com/pricing)
- [StackExchange.Redis — Exception types (RedisException, RedisConnectionException)](https://stackexchange.github.io/StackExchange.Redis/Exceptions)
- [ASP.NET Core — IDistributedCache interface](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.caching.distributed.idistributedcache?view=dotnet-plat-ext-8.0)
- [Upstash Redis — TLS connection string format `rediss://`](https://upstash.com/docs/redis/troubleshooting/ssl)

## Build Commands
```bash
# Add NuGet packages
cd src/PropelIQ.Api
dotnet add package StackExchange.Redis --version 2.*
dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis --version 8.*

# Run and check startup probe log output
dotnet run --project src/PropelIQ.Api
# Look for: "Redis connectivity probe: SUCCESS. Cache is operational."
# Or: "Redis connectivity probe: FAILED. Cache returned null."

# Simulate Redis unavailability test:
# 1. Set RedisConnection to an invalid URL in appsettings.Development.json
# 2. Run backend — confirm WARNING logs appear and app continues to start
```

## Implementation Validation Strategy
- [x] `dotnet build` exits with code 0 after adding Redis NuGet packages
- [ ] `dotnet run` starts the backend with Redis configured; Serilog outputs `Redis connectivity probe: SUCCESS` at INFO level
- [ ] `GET /api/v1/health` still returns HTTP 200 after Redis registration
- [ ] `ISlotCacheService.GetAsync` with an invalid Redis connection string returns `null` without throwing
- [ ] Serilog emits a `LogWarning` (not `LogError` or unhandled exception) when Redis is unavailable
- [x] Cache key format matches `CacheKeys.SlotAvailability(date, providerId)` pattern (no magic strings in implementation)
- [x] Default TTL is 30 seconds (`TimeSpan.FromSeconds(30)`) matching NFR-020
- [x] `appsettings.json` `RedisConnection` is an empty string placeholder (not a committed real credential)
- [x] README documents Upstash free-tier setup and production environment variable override

## Implementation Checklist
- [x] Run `dotnet add package StackExchange.Redis --version 2.*`
- [x] Run `dotnet add package Microsoft.Extensions.Caching.StackExchangeRedis --version 8.*`
- [x] Create `Infrastructure/Cache/ISlotCacheService.cs` with `GetAsync`, `SetAsync`, `RemoveAsync`
- [x] Create `Infrastructure/Cache/RedisSlotCacheService.cs` implementing `ISlotCacheService` with try/catch fallback on `RedisException`, `RedisConnectionException`, `OperationCanceledException`
- [x] Create `Infrastructure/Cache/CacheKeys.cs` with `SlotAvailability` and `WaitlistCount` key factory methods
- [x] Register `AddStackExchangeRedisCache` in `Program.cs` with `InstanceName = "PropelIQ:"`
- [x] Register `builder.Services.AddSingleton<ISlotCacheService, RedisSlotCacheService>()`
- [x] Add startup Redis probe (SET + GET round-trip) logging INFO on success
- [x] Add `RedisConnection` placeholder to `appsettings.json`
- [x] Add Upstash `rediss://` connection string (placeholder) to `appsettings.Development.json`
- [x] Add Upstash setup steps to README `## Database Setup` section
- [ ] Verify: with invalid Redis URL configured, backend starts + logs WARNING + `GetAsync` returns `null` (no unhandled exception)
