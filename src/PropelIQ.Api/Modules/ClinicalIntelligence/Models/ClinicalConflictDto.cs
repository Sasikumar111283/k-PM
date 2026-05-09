using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Models;

public sealed record ClinicalConflictPointDto(
    Guid DataPointId,
    DataCategory Category,
    string FieldName,
    string FieldValue,
    Guid SourceDocumentId,
    string SourceDocumentName,
    DateTime ExtractedAtUtc);

public sealed record ClinicalConflictDto(
    Guid ConflictId,
    string PatientId,
    ConflictType ConflictType,
    ConflictSeverity Severity,
    DateTime DetectedAtUtc,
    bool IsAcknowledged,
    string? AcknowledgedBy,
    string Summary,
    ClinicalConflictPointDto DataPointA,
    ClinicalConflictPointDto DataPointB);

public sealed record ClinicalConflictDetectionResultDto(
    string PatientId,
    int PersistedCount,
    int SkippedExistingCount,
    bool CacheAvailable,
    bool Deferred,
    bool ReevaluationQueued,
    string? DeferredReason,
    DateTime EvaluatedAtUtc);