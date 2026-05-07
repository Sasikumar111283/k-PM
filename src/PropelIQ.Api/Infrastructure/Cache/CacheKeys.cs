namespace PropelIQ.Api.Infrastructure.Cache;

/// <summary>
/// Centralised Redis cache key factory. Prevents magic strings across the codebase.
/// All keys are namespaced by the InstanceName prefix configured in AddStackExchangeRedisCache ("PropelIQ:").
/// </summary>
public static class CacheKeys
{
    // Slot availability — TTL: 30 seconds (NFR-020)
    public static string SlotAvailability(DateOnly date, string providerId)
        => $"slots:availability:{date:yyyy-MM-dd}:{providerId}";

    // Waitlist count — TTL: 30 seconds (NFR-020)
    public static string WaitlistCount(string slotId)
        => $"waitlist:count:{slotId}";
}
