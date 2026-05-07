namespace PropelIQ.Api.Infrastructure.Cache;

/// <summary>
/// Typed cache abstraction for slot availability data.
/// Null return from GetAsync signals a cache miss or Redis unavailability — callers must fall back to the database.
/// </summary>
public interface ISlotCacheService
{
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
    Task SetAsync(string key, string value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
