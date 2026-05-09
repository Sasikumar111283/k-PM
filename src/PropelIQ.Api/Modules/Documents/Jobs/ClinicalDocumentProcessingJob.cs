using Hangfire;
using Hangfire.Server;
using PropelIQ.Api.Modules.AiResilience.Services;
using PropelIQ.Api.Modules.Documents.Services;

namespace PropelIQ.Api.Modules.Documents.Jobs;

public interface IClinicalDocumentProcessingJob
{
    Task ExecuteAsync(
        Guid documentId,
        PerformContext? performContext = null,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentProcessingJob : IClinicalDocumentProcessingJob
{
    private const int RetryAttempts = 3;
    private readonly IClinicalDocumentProcessingService _clinicalDocumentProcessingService;
    private readonly IAiCircuitBreakerService _circuitBreakerService;
    private readonly ILogger<ClinicalDocumentProcessingJob> _logger;

    public ClinicalDocumentProcessingJob(
        IClinicalDocumentProcessingService clinicalDocumentProcessingService,
        IAiCircuitBreakerService circuitBreakerService,
        ILogger<ClinicalDocumentProcessingJob> logger)
    {
        _clinicalDocumentProcessingService = clinicalDocumentProcessingService;
        _circuitBreakerService = circuitBreakerService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = RetryAttempts, DelaysInSeconds = new[] { 60, 180, 420 })]
    public async Task ExecuteAsync(
        Guid documentId,
        PerformContext? performContext = null,
        CancellationToken cancellationToken = default)
    {
        // Check circuit breaker status — if circuit is open, keep document queued and re-queue for later
        var isCircuitOpen = await _circuitBreakerService.IsCircuitOpenAsync(cancellationToken);
        if (isCircuitOpen)
        {
            _logger.LogWarning(
                "Document processing skipped — AI circuit breaker is OPEN. DocumentId={DocumentId}. Document remains queued.",
                documentId);
            throw new RetryableDocumentProcessingException(
                "AI pipeline circuit breaker is open. Deferring document processing until circuit recovers.");
        }

        var retryCount = performContext?.GetJobParameter<int>("RetryCount") ?? 0;

        try
        {
            await _clinicalDocumentProcessingService.ProcessAsync(documentId, cancellationToken);
        }
        catch (RetryableDocumentProcessingException ex)
        {
            _logger.LogWarning(
                ex,
                "Retryable document processing failure. DocumentId={DocumentId}, RetryCount={RetryCount}",
                documentId,
                retryCount);

            if (retryCount >= RetryAttempts)
            {
                await _clinicalDocumentProcessingService.MarkFailedForManualReviewAsync(
                    documentId,
                    failureCode: "RETRY_EXHAUSTED",
                    failureMessage: "AI sidecar remained unavailable after retry attempts.",
                    cancellationToken);
                return;
            }

            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unrecoverable document processing error. DocumentId={DocumentId}, RetryCount={RetryCount}",
                documentId,
                retryCount);

            if (retryCount >= RetryAttempts)
            {
                await _clinicalDocumentProcessingService.MarkFailedForManualReviewAsync(
                    documentId,
                    failureCode: "PROCESSING_FATAL_ERROR",
                    failureMessage: "Document processing reached terminal failure.",
                    cancellationToken);
                return;
            }

            throw;
        }
    }
}
