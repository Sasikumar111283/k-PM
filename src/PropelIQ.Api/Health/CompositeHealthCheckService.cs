using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.AiResilience.Services;

namespace PropelIQ.Api.Health;

public interface ICompositeHealthCheckService
{
    Task<CompositeHealthSnapshot> GetHealthAsync(CancellationToken cancellationToken = default);
}

public sealed class CompositeHealthCheckService : ICompositeHealthCheckService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly IDistributedCache _cache;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IAiCircuitBreakerService _aiCircuitBreakerService;
    private readonly ILogger<CompositeHealthCheckService> _logger;

    public CompositeHealthCheckService(
        PropelIQDbContext dbContext,
        IDistributedCache cache,
        IHttpClientFactory httpClientFactory,
        IAiCircuitBreakerService aiCircuitBreakerService,
        ILogger<CompositeHealthCheckService> logger)
    {
        _dbContext = dbContext;
        _cache = cache;
        _httpClientFactory = httpClientFactory;
        _aiCircuitBreakerService = aiCircuitBreakerService;
        _logger = logger;
    }

    public async Task<CompositeHealthSnapshot> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        var database = await CheckDatabaseAsync(cancellationToken);
        var redis = await CheckRedisAsync(cancellationToken);
        var hangfire = CheckHangfire();
        var aiSidecar = await CheckAiSidecarAsync(cancellationToken);

        var overall = database.Status == "unhealthy"
            ? "unhealthy"
            : (redis.Status != "healthy" || hangfire.Status != "healthy" || aiSidecar.Status != "healthy")
                ? "degraded"
                : "healthy";

        return new CompositeHealthSnapshot(
            Status: overall,
            Timestamp: DateTimeOffset.UtcNow,
            Version: typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown",
            Components: new ComponentHealthContainer(
                Database: database,
                Redis: redis,
                Hangfire: hangfire,
                AiSidecar: aiSidecar));
    }

    private async Task<ComponentHealthStatus> CheckDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? new ComponentHealthStatus("healthy", "Database reachable")
                : new ComponentHealthStatus("unhealthy", "Database unreachable");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Database health check failed.");
            return new ComponentHealthStatus("unhealthy", "Database health probe failed");
        }
    }

    private async Task<ComponentHealthStatus> CheckRedisAsync(CancellationToken cancellationToken)
    {
        var key = $"health:redis:{Guid.NewGuid():N}";
        const string marker = "ok";

        try
        {
            await _cache.SetStringAsync(
                key,
                marker,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(15)
                },
                cancellationToken);

            var value = await _cache.GetStringAsync(key, cancellationToken);
            if (string.Equals(value, marker, StringComparison.Ordinal))
            {
                return new ComponentHealthStatus("healthy", "Redis reachable");
            }

            return new ComponentHealthStatus("degraded", "Redis returned unexpected probe payload");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis health check degraded. Booking path should fall back to direct DB.");
            return new ComponentHealthStatus("degraded", "Redis unavailable, DB fallback active");
        }
        finally
        {
            try
            {
                await _cache.RemoveAsync(key, cancellationToken);
            }
            catch
            {
                // Cleanup failure should not alter health response.
            }
        }
    }

    private static ComponentHealthStatus CheckHangfire()
    {
        try
        {
            var monitoring = JobStorage.Current.GetMonitoringApi();
            var servers = monitoring.Servers();
            return servers.Count > 0
                ? new ComponentHealthStatus("healthy", "Hangfire servers active")
                : new ComponentHealthStatus("degraded", "No active Hangfire servers");
        }
        catch
        {
            return new ComponentHealthStatus("degraded", "Hangfire monitoring unavailable");
        }
    }

    private async Task<ComponentHealthStatus> CheckAiSidecarAsync(CancellationToken cancellationToken)
    {
        try
        {
            var breakerState = await _aiCircuitBreakerService.GetCurrentStateAsync(cancellationToken);
            if (string.Equals(breakerState.State, "Open", StringComparison.OrdinalIgnoreCase))
            {
                return new ComponentHealthStatus(
                    "degraded",
                    $"AI circuit breaker open ({breakerState.MinutesUntilHalfOpenEligible ?? 0} minute(s) to probe)");
            }

            var client = _httpClientFactory.CreateClient("AiSidecar");
            using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
            using var response = await client.SendAsync(request, cancellationToken);

            return (int)response.StatusCode < 500
                ? new ComponentHealthStatus("healthy", "AI sidecar reachable")
                : new ComponentHealthStatus("degraded", $"AI sidecar returned {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI sidecar health check degraded.");
            return new ComponentHealthStatus("degraded", "AI sidecar unavailable");
        }
    }
}

public sealed record CompositeHealthSnapshot(
    string Status,
    DateTimeOffset Timestamp,
    string Version,
    ComponentHealthContainer Components);

public sealed record ComponentHealthContainer(
    ComponentHealthStatus Database,
    ComponentHealthStatus Redis,
    ComponentHealthStatus Hangfire,
    ComponentHealthStatus AiSidecar);

public sealed record ComponentHealthStatus(string Status, string Detail);
