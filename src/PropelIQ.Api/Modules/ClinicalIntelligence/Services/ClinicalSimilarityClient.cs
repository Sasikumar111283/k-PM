using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public sealed record SimilarityDuplicateLink(
    Guid DuplicateDataPointId,
    Guid CanonicalDataPointId,
    double CosineSimilarity);

public sealed record SimilarityPossibleDuplicate(
    DataCategory Category,
    Guid LeftDataPointId,
    Guid RightDataPointId,
    double CosineSimilarity,
    string Label);

public sealed record ClinicalSimilarityScoreBatchResult(
    IReadOnlyList<SimilarityDuplicateLink> DuplicateLinks,
    IReadOnlyList<SimilarityPossibleDuplicate> PossibleDuplicates,
    int ChunksProcessed,
    bool ValidationPassed,
    string Status,
    string Code,
    string Message);

public interface IClinicalSimilarityClient
{
    Task<ClinicalSimilarityScoreBatchResult> ScoreAsync(
        string patientId,
        IReadOnlyList<PatientClinicalDataPointSnapshot> candidates,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalSimilarityClient : IClinicalSimilarityClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ClinicalSimilarityClient> _logger;

    public ClinicalSimilarityClient(
        IHttpClientFactory httpClientFactory,
        ILogger<ClinicalSimilarityClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<ClinicalSimilarityScoreBatchResult> ScoreAsync(
        string patientId,
        IReadOnlyList<PatientClinicalDataPointSnapshot> candidates,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count < 2)
        {
            return new ClinicalSimilarityScoreBatchResult(
                DuplicateLinks: [],
                PossibleDuplicates: [],
                ChunksProcessed: 0,
                ValidationPassed: true,
                Status: "completed",
                Code: "SKIPPED_INSUFFICIENT_CANDIDATES",
                Message: "Similarity scoring skipped because fewer than two candidates were provided.");
        }

        var request = new SimilarityScoringRequestDto
        {
            RequestId = Guid.NewGuid().ToString("N"),
            PatientId = patientId,
            Candidates = candidates.Select(candidate => new SimilarityScoringCandidateDto
            {
                DataPointId = candidate.DataPointId.ToString(),
                SourceDocumentId = candidate.SourceDocumentId.ToString(),
                Category = candidate.Category.ToString(),
                FieldName = candidate.FieldName,
                FieldValue = candidate.FieldValue,
                ObservedAtUtc = candidate.ExtractedAtUtc,
            }).ToList(),
        };

        var payload = JsonSerializer.Serialize(request, JsonOptions);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await _httpClientFactory
            .CreateClient("ClinicalSimilaritySidecar")
            .PostAsync("/api/v1/aggregation/semantic-duplicate-scoring", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning(
                "Clinical similarity sidecar non-success response. StatusCode={StatusCode}, Body={Body}",
                response.StatusCode,
                body);

            throw new HttpRequestException(
                "Clinical similarity sidecar returned a non-success response.",
                null,
                response.StatusCode);
        }

        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        var parsed = JsonSerializer.Deserialize<SimilarityScoringResponseDto>(responseText, JsonOptions)
            ?? throw new InvalidOperationException("Clinical similarity sidecar returned an empty payload.");

        var duplicateLinks = new List<SimilarityDuplicateLink>();
        var possibleDuplicates = new List<SimilarityPossibleDuplicate>();

        foreach (var pair in parsed.Results)
        {
            if (pair.Classification.Equals("duplicate", StringComparison.OrdinalIgnoreCase))
            {
                if (!Guid.TryParse(pair.DuplicateDataPointId, out var duplicateId)
                    || !Guid.TryParse(pair.CanonicalDataPointId, out var canonicalId)
                    || duplicateId == canonicalId)
                {
                    continue;
                }

                duplicateLinks.Add(new SimilarityDuplicateLink(
                    DuplicateDataPointId: duplicateId,
                    CanonicalDataPointId: canonicalId,
                    CosineSimilarity: pair.CosineSimilarity));
                continue;
            }

            if (pair.Classification.Equals("possible_duplicate", StringComparison.OrdinalIgnoreCase)
                && Guid.TryParse(pair.LeftDataPointId, out var leftId)
                && Guid.TryParse(pair.RightDataPointId, out var rightId)
                && Enum.TryParse<DataCategory>(pair.Category, true, out var category))
            {
                possibleDuplicates.Add(new SimilarityPossibleDuplicate(
                    Category: category,
                    LeftDataPointId: leftId,
                    RightDataPointId: rightId,
                    CosineSimilarity: pair.CosineSimilarity,
                    Label: "Possible Duplicate - Review"));
            }
        }

        return new ClinicalSimilarityScoreBatchResult(
            DuplicateLinks: duplicateLinks,
            PossibleDuplicates: possibleDuplicates,
            ChunksProcessed: parsed.ChunksProcessed,
            ValidationPassed: parsed.ValidationPassed,
            Status: parsed.Status,
            Code: parsed.Code,
            Message: parsed.Message);
    }

    private sealed class SimilarityScoringRequestDto
    {
        [JsonPropertyName("request_id")]
        public string RequestId { get; set; } = string.Empty;

        [JsonPropertyName("patient_id")]
        public string PatientId { get; set; } = string.Empty;

        [JsonPropertyName("candidates")]
        public List<SimilarityScoringCandidateDto> Candidates { get; set; } = [];
    }

    private sealed class SimilarityScoringCandidateDto
    {
        [JsonPropertyName("data_point_id")]
        public string DataPointId { get; set; } = string.Empty;

        [JsonPropertyName("source_document_id")]
        public string SourceDocumentId { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("field_name")]
        public string FieldName { get; set; } = string.Empty;

        [JsonPropertyName("field_value")]
        public string FieldValue { get; set; } = string.Empty;

        [JsonPropertyName("observed_at_utc")]
        public DateTime ObservedAtUtc { get; set; }
    }

    private sealed class SimilarityScoringResponseDto
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = "retry_safe_failure";

        [JsonPropertyName("code")]
        public string Code { get; set; } = "SIMILARITY_UNKNOWN";

        [JsonPropertyName("message")]
        public string Message { get; set; } = "Similarity scoring failed.";

        [JsonPropertyName("validation_passed")]
        public bool ValidationPassed { get; set; }

        [JsonPropertyName("chunks_processed")]
        public int ChunksProcessed { get; set; }

        [JsonPropertyName("results")]
        public List<SimilarityPairResultDto> Results { get; set; } = [];
    }

    private sealed class SimilarityPairResultDto
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("left_data_point_id")]
        public string LeftDataPointId { get; set; } = string.Empty;

        [JsonPropertyName("right_data_point_id")]
        public string RightDataPointId { get; set; } = string.Empty;

        [JsonPropertyName("cosine_similarity")]
        public double CosineSimilarity { get; set; }

        [JsonPropertyName("classification")]
        public string Classification { get; set; } = string.Empty;

        [JsonPropertyName("canonical_data_point_id")]
        public string? CanonicalDataPointId { get; set; }

        [JsonPropertyName("duplicate_data_point_id")]
        public string? DuplicateDataPointId { get; set; }
    }
}
