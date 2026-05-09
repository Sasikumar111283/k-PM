using Hangfire;
using PropelIQ.Api.Modules.Documents.Models;

namespace PropelIQ.Api.Modules.Documents.Services;

public interface IClinicalDocumentQueueEstimator
{
    Task<ClinicalDocumentQueueEstimate> EstimateAsync(CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentQueueEstimator : IClinicalDocumentQueueEstimator
{
    private readonly JobStorage _jobStorage;
    private readonly ILogger<ClinicalDocumentQueueEstimator> _logger;

    public ClinicalDocumentQueueEstimator(
        JobStorage jobStorage,
        ILogger<ClinicalDocumentQueueEstimator> logger)
    {
        _jobStorage = jobStorage;
        _logger = logger;
    }

    public Task<ClinicalDocumentQueueEstimate> EstimateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var monitoringApi = _jobStorage.GetMonitoringApi();
            var enqueued = monitoringApi.EnqueuedCount("default");
            var processing = monitoringApi.ProcessingCount();
            var queueDepth = Math.Max(0, (int)(enqueued + processing));

            if (queueDepth == 0)
            {
                return Task.FromResult(new ClinicalDocumentQueueEstimate(false, null, null));
            }

            var estimatedMinutes = Math.Clamp((int)Math.Ceiling(queueDepth * 1.5d), 1, 180);
            var notice = $"Processing queue backlog detected. Estimated processing start in about {estimatedMinutes} minute(s).";

            return Task.FromResult(new ClinicalDocumentQueueEstimate(true, estimatedMinutes, notice));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to estimate clinical document queue backlog. Returning no-backlog notice.");
            return Task.FromResult(new ClinicalDocumentQueueEstimate(false, null, null));
        }
    }
}
