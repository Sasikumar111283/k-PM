using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record SlotSearchItemResponse(
    Guid SlotId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    AppointmentType AppointmentType
);

public sealed record SlotSearchMetadataResponse(
    int TotalSlots,
    bool IsEmpty,
    bool ShowWaitlistCta,
    bool IsFromCache,
    DateTime GeneratedAtUtc,
    string Message,
    string? RefreshMarker = null,
    DateTime? LastInvalidatedAtUtc = null
);

public sealed record SlotSearchResponse(
    DateOnly FromDate,
    DateOnly ToDate,
    AppointmentType AppointmentType,
    IReadOnlyList<SlotSearchItemResponse> Slots,
    SlotSearchMetadataResponse Meta
);
