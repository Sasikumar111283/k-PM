using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PropelIQ.Api.Infrastructure.Cache;
using PropelIQ.Api.Modules.CalendarSync.Models;

namespace PropelIQ.Api.Modules.CalendarSync.Services;

public interface ICalendarAuthStateService
{
    Task<CalendarAuthStateRecord> CreateAsync(
        string patientId,
        CalendarProvider provider,
        string? returnUrl,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);

    Task<CalendarAuthStateRecord?> ConsumeAsync(string state, CancellationToken cancellationToken = default);
}

public sealed class CalendarAuthStateService : ICalendarAuthStateService
{
    private const string CachePrefix = "calendar:oauth:state:";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISlotCacheService _slotCacheService;

    public CalendarAuthStateService(ISlotCacheService slotCacheService)
    {
        _slotCacheService = slotCacheService;
    }

    public async Task<CalendarAuthStateRecord> CreateAsync(
        string patientId,
        CalendarProvider provider,
        string? returnUrl,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var state = GenerateState();
        var expiresAtUtc = DateTime.UtcNow.Add(ttl);
        var record = new CalendarAuthStateRecord(
            State: state,
            PatientId: patientId,
            Provider: provider,
            ReturnUrl: returnUrl,
            ExpiresAtUtc: expiresAtUtc);

        var cacheValue = JsonSerializer.Serialize(record, JsonOptions);
        await _slotCacheService.SetAsync(
            GetCacheKey(state),
            cacheValue,
            ttl,
            cancellationToken);

        return record;
    }

    public async Task<CalendarAuthStateRecord?> ConsumeAsync(string state, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(state);
        var payload = await _slotCacheService.GetAsync(cacheKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        await _slotCacheService.RemoveAsync(cacheKey, cancellationToken);

        CalendarAuthStateRecord? record;
        try
        {
            record = JsonSerializer.Deserialize<CalendarAuthStateRecord>(payload, JsonOptions);
        }
        catch
        {
            return null;
        }

        if (record is null || record.ExpiresAtUtc < DateTime.UtcNow)
        {
            return null;
        }

        return record;
    }

    private static string GetCacheKey(string state) => $"{CachePrefix}{state}";

    private static string GenerateState()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(SHA256.HashData(bytes)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}
