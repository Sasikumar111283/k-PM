using Hangfire;
using Hangfire.Server;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Jobs;

public interface IClinicalConflictDetectionJob
{
    Task ExecuteAsync(
        string patientId,
        PerformContext? performContext = null,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalConflictDetectionJob : IClinicalConflictDetectionJob
{
    private const int RetryAttempts = 3;
    private static readonly TimeSpan ReevaluationDelay = TimeSpan.FromMinutes(15);

    private readonly IClinicalConflictDetectionService _conflictDetectionService;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<ClinicalConflictDetectionJob> _logger;

    public ClinicalConflictDetectionJob(
        IClinicalConflictDetectionService conflictDetectionService,
        IBackgroundJobClient backgroundJobClient,
        ILogger<ClinicalConflictDetectionJob> logger)
    {
        _conflictDetectionService = conflictDetectionService;
        _backgroundJobClient = backgroundJobClient;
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
            "Starting clinical conflict detection. PatientId={PatientId}, RetryCount={RetryCount}",
            patientId,
            retryCount);

        var result = await _conflictDetectionService.DetectAndPersistAsync(patientId, cancellationToken);

        if (result.Deferred)
        {
            _backgroundJobClient.Schedule<IClinicalConflictDetectionJob>(
                job => job.ExecuteAsync(patientId, null, CancellationToken.None),
                ReevaluationDelay);

            _logger.LogWarning(
                "Clinical conflict detection deferred and re-queued. PatientId={PatientId}, Reason={Reason}",
                patientId,
                result.DeferredReason ?? "Conflict lookup cache unavailable.");
            return;
        }

        _logger.LogInformation(
            "Clinical conflict detection completed. PatientId={PatientId}, PersistedCount={PersistedCount}, SkippedExistingCount={SkippedExistingCount}",
            patientId,
            result.PersistedCount,
            result.SkippedExistingCount);
    }
}