using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Models;

public sealed record AggregatedClinicalProfileDto(
    string PatientId,
    int ProcessedDocumentCount,
    int TotalDataPointCount,
    int DuplicateLinksApplied,
    int PossibleDuplicateCount,
    int PendingDedupCount,
    int ChunkSize,
    int ChunksProcessed,
    int MaxDedupChainDepth,
    DateTime RefreshedAtUtc,
    IReadOnlyList<AggregatedCategorySummaryDto> Categories,
    IReadOnlyList<CanonicalSourceReferenceDto> CanonicalSourceReferences,
    IReadOnlyList<ClinicalDedupPendingItemDto> PendingDedupItems);

public sealed record AggregatedCategorySummaryDto(
    DataCategory Category,
    int TotalCount,
    int DuplicateCount);

public sealed record PossibleDuplicateReviewItem(
    DataCategory Category,
    Guid LeftDataPointId,
    Guid RightDataPointId,
    double CosineSimilarity,
    string Label);

public sealed record CategoryAggregationStatistics(
    DataCategory Category,
    int TotalCount,
    int DuplicateCount);
