using System.Security;
using Hangfire;
using PropelIQ.Api.Modules.ClinicalIntelligence.Jobs;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;
using PropelIQ.Api.Modules.Documents.Models;

namespace PropelIQ.Api.Modules.Documents.Services;

public sealed class RetryableDocumentProcessingException : Exception
{
    public RetryableDocumentProcessingException(string message)
        : base(message)
    {
    }
}

public interface IClinicalDocumentProcessingService
{
    Task ProcessAsync(Guid documentId, CancellationToken cancellationToken = default);

    Task MarkFailedForManualReviewAsync(
        Guid documentId,
        string failureCode,
        string failureMessage,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentProcessingService : IClinicalDocumentProcessingService
{
    private readonly IClinicalDocumentService _clinicalDocumentService;
    private readonly IClinicalDocumentAiClient _clinicalDocumentAiClient;
    private readonly IPatientClinicalDataPointService _patientClinicalDataPointService;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IProcessingSlaMetricsService _processingSlaMetricsService;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly ILogger<ClinicalDocumentProcessingService> _logger;

    public ClinicalDocumentProcessingService(
        IClinicalDocumentService clinicalDocumentService,
        IClinicalDocumentAiClient clinicalDocumentAiClient,
        IPatientClinicalDataPointService patientClinicalDataPointService,
        IBackgroundJobClient backgroundJobClient,
        IProcessingSlaMetricsService processingSlaMetricsService,
        IWebHostEnvironment webHostEnvironment,
        ILogger<ClinicalDocumentProcessingService> logger)
    {
        _clinicalDocumentService = clinicalDocumentService;
        _clinicalDocumentAiClient = clinicalDocumentAiClient;
        _patientClinicalDataPointService = patientClinicalDataPointService;
        _backgroundJobClient = backgroundJobClient;
        _processingSlaMetricsService = processingSlaMetricsService;
        _webHostEnvironment = webHostEnvironment;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var document = await _clinicalDocumentService.GetForProcessingAsync(documentId, cancellationToken);
        if (document is null)
        {
            _logger.LogInformation(
                "Skipping document processing because document is absent or already terminal. DocumentId={DocumentId}",
                documentId);
            return;
        }

        var fileBytes = await ReadDocumentBytesAsync(document.StoragePath, cancellationToken);
        var sidecarRequest = new ClinicalDocumentProcessingRequestDto
        {
            RequestId = Guid.NewGuid().ToString("N"),
            DocumentId = document.DocumentId.ToString(),
            PatientId = document.PatientId,
            FileName = document.FileName,
            MimeType = "application/pdf",
            DocumentBase64 = Convert.ToBase64String(fileBytes),
        };

        var sidecarResult = await _clinicalDocumentAiClient.ProcessAsync(sidecarRequest, cancellationToken);
        if (sidecarResult.Status.Equals("retry_safe_failure", StringComparison.OrdinalIgnoreCase))
        {
            throw new RetryableDocumentProcessingException(
                $"Retry-safe sidecar failure: {sidecarResult.Code} ({sidecarResult.Message})");
        }

        if (!sidecarResult.ValidationPassed
            || sidecarResult.Status.Equals("manual_review_required", StringComparison.OrdinalIgnoreCase)
            || sidecarResult.ProcessingStatus.Equals("Failed", StringComparison.OrdinalIgnoreCase))
        {
            await MarkFailedForManualReviewAsync(
                documentId,
                sidecarResult.Code,
                sidecarResult.Message,
                cancellationToken);
            return;
        }

        var extractedAt = DateTime.UtcNow;
        var dataPoints = new List<ClinicalDataPointInput>(sidecarResult.Fields.Count);
        foreach (var field in sidecarResult.Fields)
        {
            if (!Enum.TryParse<DataCategory>(field.Category, ignoreCase: true, out var category))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(field.FieldName) || string.IsNullOrWhiteSpace(field.FieldValue))
            {
                continue;
            }

            dataPoints.Add(new ClinicalDataPointInput(
                Category: category,
                FieldName: field.FieldName,
                FieldValue: field.FieldValue,
                ExtractedAtUtc: extractedAt));
        }

        var persistedCount = await _patientClinicalDataPointService.ReplaceForDocumentAsync(
            document.PatientId,
            document.DocumentId,
            dataPoints,
            cancellationToken);

        var completedAt = DateTime.UtcNow;
        await _clinicalDocumentService.MarkCompletedAsync(document.DocumentId, completedAt, cancellationToken);

        _processingSlaMetricsService.RecordCompletion(
            documentId: document.DocumentId,
            patientId: document.PatientId,
            uploadedAtUtc: document.UploadedAt,
            completedAtUtc: completedAt,
            persistedDataPointCount: persistedCount,
            sidecarProcessingTimeMs: sidecarResult.ProcessingTimeMs,
            extractionMethod: sidecarResult.ExtractionMethod);

        _logger.LogInformation(
            "Clinical document processing completed. DocumentId={DocumentId}, PersistedDataPoints={PersistedDataPoints}, SidecarCode={SidecarCode}",
            document.DocumentId,
            persistedCount,
            sidecarResult.Code);

        _backgroundJobClient.Enqueue<IClinicalDataAggregationJob>(
            job => job.ExecuteAsync(document.PatientId, null, CancellationToken.None));
    }

    public Task MarkFailedForManualReviewAsync(
        Guid documentId,
        string failureCode,
        string failureMessage,
        CancellationToken cancellationToken = default)
    {
        return _clinicalDocumentService.MarkFailedAsync(
            documentId,
            manualReviewRequired: true,
            failureCode,
            failureMessage,
            cancellationToken);
    }

    private async Task<byte[]> ReadDocumentBytesAsync(
        string relativeStoragePath,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativeStoragePath);

        var normalizedRelative = relativeStoragePath.Replace('/', Path.DirectorySeparatorChar);
        var root = Path.GetFullPath(_webHostEnvironment.ContentRootPath);
        var fullPath = Path.GetFullPath(Path.Combine(root, normalizedRelative));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new SecurityException("Document storage path resolves outside of the content root.");
        }

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Clinical document storage file was not found.", fullPath);
        }

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }
}
