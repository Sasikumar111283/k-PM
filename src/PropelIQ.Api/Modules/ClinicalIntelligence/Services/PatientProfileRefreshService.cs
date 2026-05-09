using Microsoft.Extensions.Caching.Distributed;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IPatientProfileRefreshService
{
    Task RefreshAsync(string patientId, CancellationToken cancellationToken = default);
}

public sealed class PatientProfileRefreshService : IPatientProfileRefreshService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<PatientProfileRefreshService> _logger;

    public PatientProfileRefreshService(
        IDistributedCache cache,
        ILogger<PatientProfileRefreshService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task RefreshAsync(string patientId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var cacheKey = $"clinical:profile:360:{patientId}";
        await _cache.RemoveAsync(cacheKey, cancellationToken);

        _logger.LogInformation(
            "Patient 360 profile cache invalidated. PatientId={PatientId}, CacheKey={CacheKey}",
            patientId,
            cacheKey);
    }
}
