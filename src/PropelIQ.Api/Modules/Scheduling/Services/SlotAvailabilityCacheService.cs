using System.Text.Json;
using PropelIQ.Api.Infrastructure.Cache;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Models;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface ISlotAvailabilityCacheService
{
    Task<SlotSearchResponse> GetOrLoadAsync(
        SlotSearchRequest request,
        CancellationToken cancellationToken = default);

    Task InvalidateBySlotDateAsync(
        DateTime slotStartDateTimeUtc,
        CancellationToken cancellationToken = default);
}

public sealed class SlotAvailabilityCacheService : ISlotAvailabilityCacheService
{
    private static readonly TimeSpan SearchTtl = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan SearchIndexTtl = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan SearchRefreshMarkerTtl = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly ISlotCacheService _slotCacheService;
    private readonly ISlotSearchService _slotSearchService;
    private readonly ILogger<SlotAvailabilityCacheService> _logger;

    public SlotAvailabilityCacheService(
        ISlotCacheService slotCacheService,
        ISlotSearchService slotSearchService,
        ILogger<SlotAvailabilityCacheService> logger)
    {
        _slotCacheService = slotCacheService;
        _slotSearchService = slotSearchService;
        _logger = logger;
    }

    public async Task<SlotSearchResponse> GetOrLoadAsync(
        SlotSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointmentType = request.AppointmentType ?? AppointmentType.InPerson;
        var cacheKey = CacheKeys.SlotSearchRange(request.FromDate, request.ToDate, appointmentType);
        var refreshContract = await GetLatestRefreshContractAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var cachedPayload = await _slotCacheService.GetAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cachedPayload))
        {
            try
            {
                var cachedResponse = JsonSerializer.Deserialize<SlotSearchResponse>(cachedPayload, SerializerOptions);
                if (cachedResponse is not null)
                {
                    _logger.LogDebug("Slot search served from cache for key {CacheKey}.", cacheKey);
                    return cachedResponse with
                    {
                        Meta = cachedResponse.Meta with
                        {
                            IsFromCache = true,
                            RefreshMarker = refreshContract.RefreshMarker,
                            LastInvalidatedAtUtc = refreshContract.LastInvalidatedAtUtc,
                        },
                    };
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Corrupt slot search cache payload for key {CacheKey}.", cacheKey);
                await _slotCacheService.RemoveAsync(cacheKey, cancellationToken);
            }
        }

        var slots = await _slotSearchService.SearchAvailableSlotsAsync(request, cancellationToken);
        var response = BuildResponse(
            request,
            appointmentType,
            slots,
            isFromCache: false,
            refreshContract.RefreshMarker,
            refreshContract.LastInvalidatedAtUtc);

        var serialized = JsonSerializer.Serialize(response, SerializerOptions);
        await _slotCacheService.SetAsync(cacheKey, serialized, SearchTtl, cancellationToken);
        await TrackSearchKeyByDateAsync(request.FromDate, request.ToDate, cacheKey, cancellationToken);

        return response;
    }

    public async Task InvalidateBySlotDateAsync(
        DateTime slotStartDateTimeUtc,
        CancellationToken cancellationToken = default)
    {
        var slotDate = DateOnly.FromDateTime(slotStartDateTimeUtc.Date);
        var indexKey = CacheKeys.SlotSearchDateIndex(slotDate);
        await SetRefreshMarkerAsync(slotDate, cancellationToken);

        var indexPayload = await _slotCacheService.GetAsync(indexKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(indexPayload))
        {
            return;
        }

        IReadOnlyList<string> searchKeys;
        try
        {
            searchKeys = JsonSerializer.Deserialize<List<string>>(indexPayload, SerializerOptions) ?? [];
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Corrupt slot search index payload for key {IndexKey}.", indexKey);
            await _slotCacheService.RemoveAsync(indexKey, cancellationToken);
            return;
        }

        foreach (var searchKey in searchKeys)
        {
            await _slotCacheService.RemoveAsync(searchKey, cancellationToken);
        }

        await _slotCacheService.RemoveAsync(indexKey, cancellationToken);
        _logger.LogInformation(
            "Invalidated {KeyCount} slot search cache key(s) for slot date {SlotDate}.",
            searchKeys.Count,
            slotDate);
    }

    private async Task TrackSearchKeyByDateAsync(
        DateOnly fromDate,
        DateOnly toDate,
        string searchKey,
        CancellationToken cancellationToken)
    {
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            var indexKey = CacheKeys.SlotSearchDateIndex(date);
            var payload = await _slotCacheService.GetAsync(indexKey, cancellationToken);

            List<string> keys;
            try
            {
                keys = string.IsNullOrWhiteSpace(payload)
                    ? []
                    : JsonSerializer.Deserialize<List<string>>(payload, SerializerOptions) ?? [];
            }
            catch (JsonException)
            {
                keys = [];
            }

            if (!keys.Contains(searchKey, StringComparer.Ordinal))
            {
                keys.Add(searchKey);
                var serialized = JsonSerializer.Serialize(keys, SerializerOptions);
                await _slotCacheService.SetAsync(indexKey, serialized, SearchIndexTtl, cancellationToken);
            }
        }
    }

    private static SlotSearchResponse BuildResponse(
        SlotSearchRequest request,
        AppointmentType appointmentType,
        IReadOnlyList<SlotSearchItemResponse> slots,
        bool isFromCache,
        string? refreshMarker,
        DateTime? lastInvalidatedAtUtc)
    {
        var isEmpty = slots.Count == 0;

        var meta = new SlotSearchMetadataResponse(
            TotalSlots: slots.Count,
            IsEmpty: isEmpty,
            ShowWaitlistCta: isEmpty,
            IsFromCache: isFromCache,
            GeneratedAtUtc: DateTime.UtcNow,
            Message: isEmpty ? "No slots available for the selected date range." : "Slots available.",
            RefreshMarker: refreshMarker,
            LastInvalidatedAtUtc: lastInvalidatedAtUtc);

        return new SlotSearchResponse(
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            AppointmentType: appointmentType,
            Slots: slots,
            Meta: meta);
    }

    private async Task<(string? RefreshMarker, DateTime? LastInvalidatedAtUtc)> GetLatestRefreshContractAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        DateTime? latestUtc = null;

        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            var markerKey = CacheKeys.SlotSearchRefreshMarker(date);
            var markerPayload = await _slotCacheService.GetAsync(markerKey, cancellationToken);
            if (string.IsNullOrWhiteSpace(markerPayload))
            {
                continue;
            }

            if (!DateTime.TryParse(markerPayload, out var markerUtc))
            {
                continue;
            }

            markerUtc = DateTime.SpecifyKind(markerUtc, DateTimeKind.Utc);
            if (!latestUtc.HasValue || markerUtc > latestUtc.Value)
            {
                latestUtc = markerUtc;
            }
        }

        if (!latestUtc.HasValue)
        {
            return (null, null);
        }

        return (latestUtc.Value.ToString("O"), latestUtc);
    }

    private async Task SetRefreshMarkerAsync(DateOnly slotDate, CancellationToken cancellationToken)
    {
        var markerKey = CacheKeys.SlotSearchRefreshMarker(slotDate);
        var markerValue = DateTime.UtcNow.ToString("O");
        await _slotCacheService.SetAsync(
            markerKey,
            markerValue,
            SearchRefreshMarkerTtl,
            cancellationToken);
    }
}
