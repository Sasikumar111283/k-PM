using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Models;

public enum Patient360ReviewStatus
{
    AiUnreviewed = 0,
    Confirmed = 1,
    Unreviewed = 2,
}

public sealed record Patient360CitationDto(
    Guid SourceDocumentId,
    string SourceDocumentName,
    string ExtractedTextSnippet,
    IReadOnlyList<Guid> RelatedSourceDocumentIds);

public sealed record Patient360TabItemDto(
    Guid DataPointId,
    string Category,
    string FieldName,
    string FieldValue,
    DateTime ExtractedAtUtc,
    Patient360ReviewStatus ReviewStatus,
    string ReviewStatusLabel,
    Patient360CitationDto Citation);

public sealed record Patient360CategoryTabDto(
    string Category,
    int TotalCount,
    IReadOnlyList<Patient360TabItemDto> Items,
    string EmptyStateMessage);

public sealed record Patient360CategorySummaryDto(
    string Category,
    int TotalCount,
    int DuplicateCount);

public sealed record Patient360TabbedDto(
    string PatientId,
    DateTime RefreshedAtUtc,
    int TotalDataPointCount,
    int DuplicateLinksApplied,
    int PendingDedupCount,
    int MaxDedupChainDepth,
    bool ProcessingInProgress,
    IReadOnlyList<Patient360CategorySummaryDto> Categories,
    Patient360CategoryTabDto Vitals,
    Patient360CategoryTabDto Medications,
    Patient360CategoryTabDto Diagnoses,
    Patient360CategoryTabDto Allergies,
    IReadOnlyList<Patient360TabItemDto> DataPoints);

internal static class Patient360CategoryNames
{
    public static string ToDisplayName(DataCategory category) => category switch
    {
        DataCategory.Vital => "Vitals",
        DataCategory.Medication => "Medications",
        DataCategory.Diagnosis => "Diagnoses",
        DataCategory.Allergy => "Allergies",
        _ => "Unknown",
    };
}