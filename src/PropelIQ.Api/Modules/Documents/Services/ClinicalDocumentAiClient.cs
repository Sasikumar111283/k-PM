using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PropelIQ.Api.Modules.AiResilience.Services;
using PropelIQ.Api.Modules.Documents.Models;

namespace PropelIQ.Api.Modules.Documents.Services;

public interface IClinicalDocumentAiClient
{
    Task<ClinicalDocumentProcessingResultDto> ProcessAsync(
        ClinicalDocumentProcessingRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentAiClient : IClinicalDocumentAiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IAiCircuitBreakerService _circuitBreakerService;
    private readonly ILogger<ClinicalDocumentAiClient> _logger;

    public ClinicalDocumentAiClient(
        IHttpClientFactory httpClientFactory,
        IAiCircuitBreakerService circuitBreakerService,
        ILogger<ClinicalDocumentAiClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _circuitBreakerService = circuitBreakerService;
        _logger = logger;
    }

    public async Task<ClinicalDocumentProcessingResultDto> ProcessAsync(
        ClinicalDocumentProcessingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (await _circuitBreakerService.IsCircuitOpenAsync(cancellationToken))
        {
            _logger.LogWarning(
                "Skipping document AI call because circuit breaker is OPEN. DocumentId={DocumentId}",
                request.DocumentId);

            return RetrySafeFallback(
                code: "AI_CIRCUIT_OPEN",
                message: "AI circuit breaker is open.");
        }

        try
        {
            using var content = new StringContent(
                JsonSerializer.Serialize(request, JsonOptions),
                Encoding.UTF8,
                "application/json");

            var client = _httpClientFactory.CreateClient("DocumentAiSidecar");
            using var response = await client.PostAsync(
                "/api/v1/documents/clinical-processing",
                content,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Document sidecar returned status {StatusCode} for DocumentId {DocumentId}.",
                    response.StatusCode,
                    request.DocumentId);

                await _circuitBreakerService.RecordFailureAsync(
                    $"Document sidecar non-success status {(int)response.StatusCode}",
                    cancellationToken);

                return RetrySafeFallback(
                    code: "SIDECAR_NON_SUCCESS",
                    message: "Sidecar returned a non-success status.");
            }

            var payload = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<ClinicalDocumentProcessingResultDto>(payload, JsonOptions);
            if (result is null)
            {
                await _circuitBreakerService.RecordFailureAsync(
                    "Document sidecar empty payload",
                    cancellationToken);

                return RetrySafeFallback(
                    code: "SIDECAR_EMPTY_PAYLOAD",
                    message: "Sidecar returned an empty payload.");
            }

            await _circuitBreakerService.RecordSuccessAsync(cancellationToken);

            return result;
        }
        catch (TaskCanceledException)
        {
            await _circuitBreakerService.RecordFailureAsync("Document sidecar timeout", cancellationToken);
            return RetrySafeFallback(
                code: "SIDECAR_TIMEOUT",
                message: "Sidecar timeout during processing.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                ex,
                "Document sidecar unreachable for DocumentId {DocumentId}.",
                request.DocumentId);

            await _circuitBreakerService.RecordFailureAsync("Document sidecar unreachable", cancellationToken);

            return RetrySafeFallback(
                code: "SIDECAR_UNREACHABLE",
                message: "Sidecar is unreachable.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected sidecar error for DocumentId {DocumentId}.",
                request.DocumentId);

            await _circuitBreakerService.RecordFailureAsync("Document sidecar unexpected error", cancellationToken);

            return RetrySafeFallback(
                code: "SIDECAR_UNEXPECTED_ERROR",
                message: "Unexpected sidecar processing error.");
        }
    }

    private static ClinicalDocumentProcessingResultDto RetrySafeFallback(
        string code,
        string message)
    {
        return new ClinicalDocumentProcessingResultDto
        {
            Status = "retry_safe_failure",
            Code = code,
            Message = message,
            ProcessingStatus = "Failed",
            ExtractionMethod = "none",
            ManualReviewRequired = true,
            ValidationPassed = false,
            Fields = [],
        };
    }
}
