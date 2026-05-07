using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;

namespace PropelIQ.Api.Infrastructure.Cache;

/// <summary>
/// Redis implementation of ISlotCacheService using IDistributedCache.
/// Catches Redis-specific exceptions and returns null on failure — callers fall back to the database.
/// Default TTL is 30 seconds per NFR-020 (maximum cache staleness for slot availability).
/// </summary>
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
            return null; // caller falls back to DB — no unhandled exception propagated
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
            // Non-fatal: cache write failure does not block the caller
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
