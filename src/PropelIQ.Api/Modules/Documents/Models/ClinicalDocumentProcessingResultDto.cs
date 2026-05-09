using System.Text.Json.Serialization;

namespace PropelIQ.Api.Modules.Documents.Models;

public sealed class ClinicalDocumentProcessingRequestDto
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; init; } = string.Empty;

    [JsonPropertyName("document_id")]
    public string DocumentId { get; init; } = string.Empty;

    [JsonPropertyName("patient_id")]
    public string PatientId { get; init; } = string.Empty;

    [JsonPropertyName("file_name")]
    public string FileName { get; init; } = string.Empty;

    [JsonPropertyName("mime_type")]
    public string MimeType { get; init; } = "application/pdf";

    [JsonPropertyName("document_base64")]
    public string DocumentBase64 { get; init; } = string.Empty;
}

public sealed class ClinicalDocumentProcessingResultDto
{
    [JsonPropertyName("status")]
    public string Status { get; init; } = "retry_safe_failure";

    [JsonPropertyName("code")]
    public string Code { get; init; } = "SIDE_CAR_UNAVAILABLE";

    [JsonPropertyName("message")]
    public string Message { get; init; } = "AI processing sidecar unavailable.";

    [JsonPropertyName("processing_status")]
    public string ProcessingStatus { get; init; } = "Failed";

    [JsonPropertyName("extraction_method")]
    public string ExtractionMethod { get; init; } = "none";

    [JsonPropertyName("fallback_applied")]
    public bool FallbackApplied { get; init; }

    [JsonPropertyName("validation_passed")]
    public bool ValidationPassed { get; init; }

    [JsonPropertyName("manual_review_required")]
    public bool ManualReviewRequired { get; init; } = true;

    [JsonPropertyName("fields")]
    public List<ClinicalDocumentExtractedFieldDto> Fields { get; init; } = [];

    [JsonPropertyName("token_usage")]
    public int TokenUsage { get; init; }

    [JsonPropertyName("dropped_low_confidence")]
    public int DroppedLowConfidence { get; init; }

    [JsonPropertyName("schema_errors")]
    public int SchemaErrors { get; init; }

    [JsonPropertyName("processing_time_ms")]
    public int ProcessingTimeMs { get; init; }
}

public sealed class ClinicalDocumentExtractedFieldDto
{
    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("field_name")]
    public string FieldName { get; init; } = string.Empty;

    [JsonPropertyName("field_value")]
    public string FieldValue { get; init; } = string.Empty;

    [JsonPropertyName("confidence")]
    public decimal Confidence { get; init; }

    [JsonPropertyName("source_excerpt")]
    public string SourceExcerpt { get; init; } = string.Empty;
}
