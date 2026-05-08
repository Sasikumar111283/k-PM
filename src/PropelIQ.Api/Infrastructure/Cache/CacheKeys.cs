namespace PropelIQ.Api.Infrastructure.Cache;

using PropelIQ.Api.Modules.Scheduling.Enums;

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

    // Slot search by date range + appointment type — TTL: 30 seconds (NFR-020)
    public static string SlotSearchRange(DateOnly fromDate, DateOnly toDate, AppointmentType appointmentType)
        => $"slots:search:{fromDate:yyyy-MM-dd}:{toDate:yyyy-MM-dd}:{appointmentType}";

    // Secondary index by calendar day to support invalidation after booking events.
    public static string SlotSearchDateIndex(DateOnly date)
        => $"slots:search-index:{date:yyyy-MM-dd}";

    // Date-level refresh marker for staff polling contracts.
    public static string SlotSearchRefreshMarker(DateOnly date)
        => $"slots:search-refresh-marker:{date:yyyy-MM-dd}";

    // Reserved-slot hold release job id by slot.
    public static string SlotReservedReleaseJob(Guid slotId)
        => $"slots:reserved-release:{slotId:D}";
}
