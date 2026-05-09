using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Models;

public sealed record ClinicalDedupPendingItemDto(
    Guid DataPointId,
    DataCategory Category,
    string FieldName,
    string Reason);

public sealed record CanonicalSourceReferenceDto(
    Guid CanonicalDataPointId,
    IReadOnlyList<Guid> SourceDocumentIds);

public sealed record ClinicalPossibleDuplicateItemDto(
    DataCategory Category,
    Guid LeftDataPointId,
    Guid RightDataPointId,
    double CosineSimilarity,
    string Label);

public sealed record ClinicalDedupResultDto(
    IReadOnlyDictionary<Guid, Guid> DuplicateToCanonical,
    IReadOnlyList<ClinicalPossibleDuplicateItemDto> PossibleDuplicates,
    IReadOnlyList<ClinicalDedupPendingItemDto> PendingItems,
    int MaxChainDepth);
