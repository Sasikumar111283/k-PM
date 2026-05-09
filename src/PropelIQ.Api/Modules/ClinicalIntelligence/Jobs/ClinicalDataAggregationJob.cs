using Hangfire;
using Hangfire.Server;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Jobs;

public interface IClinicalDataAggregationJob
{
    Task ExecuteAsync(
        string patientId,
        PerformContext? performContext = null,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDataAggregationJob : IClinicalDataAggregationJob
{
    private const int RetryAttempts = 3;
    private readonly IClinicalDataAggregationService _aggregationService;
    private readonly ILogger<ClinicalDataAggregationJob> _logger;

    public ClinicalDataAggregationJob(
        IClinicalDataAggregationService aggregationService,
        ILogger<ClinicalDataAggregationJob> logger)
    {
        _aggregationService = aggregationService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = RetryAttempts, DelaysInSeconds = new[] { 60, 180, 420 })]
    public async Task ExecuteAsync(
        string patientId,
        PerformContext? performContext = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var retryCount = performContext?.GetJobParameter<int>("RetryCount") ?? 0;

        _logger.LogInformation(
            "Starting clinical data aggregation. PatientId={PatientId}, RetryCount={RetryCount}",
            patientId,
            retryCount);

        var result = await _aggregationService.AggregatePatientAsync(patientId, cancellationToken);

        if (result.MaxDedupChainDepth > 1)
        {
            throw new InvalidOperationException(
                $"Dedup chain depth invariant violated for patient {patientId}. Observed depth: {result.MaxDedupChainDepth}.");
        }

        _logger.LogInformation(
            "Clinical data aggregation completed. PatientId={PatientId}, DataPoints={DataPoints}, DuplicateLinks={DuplicateLinks}, PossibleDuplicates={PossibleDuplicates}, PendingDedup={PendingDedup}, ChainDepth={ChainDepth}, Chunks={Chunks}",
            patientId,
            result.TotalDataPointCount,
            result.DuplicateLinksApplied,
            result.PossibleDuplicateCount,
            result.PendingDedupCount,
            result.MaxDedupChainDepth,
            result.ChunksProcessed);
    }
}
