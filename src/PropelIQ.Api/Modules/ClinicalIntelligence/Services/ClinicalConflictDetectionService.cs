using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.ClinicalIntelligence.Models;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IClinicalConflictDetectionService
{
    Task<ClinicalConflictDetectionResultDto> DetectAndPersistAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicalConflictDto>> GetByPatientAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<ClinicalConflictDto?> AcknowledgeAsync(
        Guid conflictId,
        string acknowledgedByUserId,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalConflictDetectionService : IClinicalConflictDetectionService
{
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly IClinicalConflictLookupService _lookupService;
    private readonly ILogger<ClinicalConflictDetectionService> _logger;

    public ClinicalConflictDetectionService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        IClinicalConflictLookupService lookupService,
        ILogger<ClinicalConflictDetectionService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _lookupService = lookupService;
        _logger = logger;
    }

    public async Task<ClinicalConflictDetectionResultDto> DetectAndPersistAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var evaluatedAtUtc = DateTime.UtcNow;
        var catalog = _lookupService.LoadCatalog();
        if (!catalog.IsReady)
        {
            return new ClinicalConflictDetectionResultDto(
                PatientId: patientId,
                PersistedCount: 0,
                SkippedExistingCount: 0,
                CacheAvailable: false,
                Deferred: true,
                ReevaluationQueued: false,
                DeferredReason: "Clinical conflict interaction cache is unavailable.",
                EvaluatedAtUtc: evaluatedAtUtc);
        }

        var dataPoints = await LoadDataPointsAsync(patientId, cancellationToken);
        if (dataPoints.Count < 2)
        {
            return new ClinicalConflictDetectionResultDto(
                PatientId: patientId,
                PersistedCount: 0,
                SkippedExistingCount: 0,
                CacheAvailable: true,
                Deferred: false,
                ReevaluationQueued: false,
                DeferredReason: null,
                EvaluatedAtUtc: evaluatedAtUtc);
        }

        var existingKeys = await LoadExistingConflictKeysAsync(patientId, cancellationToken);
        var candidates = BuildConflictCandidates(dataPoints, catalog);
        var newConflicts = new List<ClinicalConflict>();
        var skippedExistingCount = 0;

        foreach (var candidate in candidates)
        {
            var key = ConflictKey.Create(candidate.ConflictType, candidate.DataPointA.DataPointId, candidate.DataPointB.DataPointId);
            if (existingKeys.Contains(key))
            {
                skippedExistingCount++;
                continue;
            }

            existingKeys.Add(key);
            newConflicts.Add(new ClinicalConflict
            {
                PatientId = patientId,
                ConflictType = candidate.ConflictType,
                Severity = candidate.Severity,
                DataPointId_A = candidate.DataPointA.DataPointId,
                DataPointId_B = candidate.DataPointB.DataPointId,
                DetectedAt = evaluatedAtUtc,
                IsAcknowledged = false,
                AcknowledgedBy = null,
            });
        }

        if (newConflicts.Count > 0)
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            await dbContext.ClinicalConflicts.AddRangeAsync(newConflicts, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "Clinical conflict detection completed. PatientId={PatientId}, CandidateCount={CandidateCount}, PersistedCount={PersistedCount}, SkippedExistingCount={SkippedExistingCount}",
            patientId,
            candidates.Count,
            newConflicts.Count,
            skippedExistingCount);

        return new ClinicalConflictDetectionResultDto(
            PatientId: patientId,
            PersistedCount: newConflicts.Count,
            SkippedExistingCount: skippedExistingCount,
            CacheAvailable: true,
            Deferred: false,
            ReevaluationQueued: false,
            DeferredReason: null,
            EvaluatedAtUtc: evaluatedAtUtc);
    }

    public async Task<IReadOnlyList<ClinicalConflictDto>> GetByPatientAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var conflicts = await dbContext.ClinicalConflicts
            .AsNoTracking()
            .Where(conflict => conflict.PatientId == patientId)
            .OrderByDescending(conflict => conflict.DetectedAt)
            .ThenBy(conflict => conflict.ConflictId)
            .ToListAsync(cancellationToken);

        var points = await LoadPointIndexAsync(patientId, cancellationToken);
        return conflicts
            .Select(conflict => MapConflict(conflict, points))
            .ToList();
    }

    public async Task<ClinicalConflictDto?> AcknowledgeAsync(
        Guid conflictId,
        string acknowledgedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (conflictId == Guid.Empty)
        {
            throw new ArgumentException("Conflict ID is required.", nameof(conflictId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(acknowledgedByUserId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var conflict = await dbContext.ClinicalConflicts
            .FirstOrDefaultAsync(item => item.ConflictId == conflictId, cancellationToken);

        if (conflict is null)
        {
            return null;
        }

        conflict.IsAcknowledged = true;
        conflict.AcknowledgedBy = acknowledgedByUserId;
        await dbContext.SaveChangesAsync(cancellationToken);

        var points = await LoadPointIndexAsync(conflict.PatientId, cancellationToken);
        return MapConflict(conflict, points);
    }

    private async Task<List<PatientConflictPointProjection>> LoadDataPointsAsync(
        string patientId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId && !row.IsDuplicate)
            .Join(
                dbContext.ClinicalDocuments.AsNoTracking(),
                dataPoint => dataPoint.SourceDocumentId,
                document => document.DocumentId,
                (dataPoint, document) => new PatientConflictPointProjection(
                    dataPoint.DataPointId,
                    dataPoint.Category,
                    dataPoint.FieldName,
                    dataPoint.FieldValue,
                    dataPoint.ExtractedAt,
                    dataPoint.SourceDocumentId,
                    document.FileName))
            .ToListAsync(cancellationToken);
    }

    private async Task<HashSet<ConflictKey>> LoadExistingConflictKeysAsync(
        string patientId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var rows = await dbContext.ClinicalConflicts
            .AsNoTracking()
            .Where(conflict => conflict.PatientId == patientId)
            .Select(conflict => new
            {
                conflict.ConflictType,
                conflict.DataPointId_A,
                conflict.DataPointId_B,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => ConflictKey.Create(row.ConflictType, row.DataPointId_A, row.DataPointId_B))
            .ToHashSet();
    }

    private IReadOnlyList<ConflictCandidate> BuildConflictCandidates(
        IReadOnlyList<PatientConflictPointProjection> dataPoints,
        ClinicalConflictLookupCatalog catalog)
    {
        var candidates = new List<ConflictCandidate>();

        var medicationPoints = dataPoints.Where(point => point.Category == DataCategory.Medication).ToList();
        for (var leftIndex = 0; leftIndex < medicationPoints.Count; leftIndex++)
        {
            for (var rightIndex = leftIndex + 1; rightIndex < medicationPoints.Count; rightIndex++)
            {
                foreach (var rule in catalog.MedicationInteractions)
                {
                    var summary = TryMatch(medicationPoints[leftIndex].FieldValue, medicationPoints[rightIndex].FieldValue, rule, out var severity);
                    if (summary is null || severity is null)
                    {
                        continue;
                    }

                    candidates.Add(new ConflictCandidate(
                        ConflictType.MedicationInteraction,
                        severity.Value,
                        medicationPoints[leftIndex],
                        medicationPoints[rightIndex],
                        summary));
                    break;
                }
            }
        }

        var diagnosisPoints = dataPoints.Where(point => point.Category == DataCategory.Diagnosis).ToList();
        for (var leftIndex = 0; leftIndex < diagnosisPoints.Count; leftIndex++)
        {
            for (var rightIndex = leftIndex + 1; rightIndex < diagnosisPoints.Count; rightIndex++)
            {
                foreach (var rule in catalog.DiagnosisContradictions)
                {
                    var summary = TryMatch(diagnosisPoints[leftIndex].FieldValue, diagnosisPoints[rightIndex].FieldValue, rule, out var severity);
                    if (summary is null || severity is null)
                    {
                        continue;
                    }

                    candidates.Add(new ConflictCandidate(
                        ConflictType.DiagnosisContradiction,
                        severity.Value,
                        diagnosisPoints[leftIndex],
                        diagnosisPoints[rightIndex],
                        summary));
                    break;
                }
            }
        }

        return candidates;
    }

    private static string? TryMatch(
        string leftValue,
        string rightValue,
        MedicationInteractionRule rule,
        out ConflictSeverity? severity)
    {
        if (Matches(leftValue, rightValue, rule.FirstMedication, rule.SecondMedication))
        {
            severity = rule.Severity;
            return rule.Summary;
        }

        severity = null;
        return null;
    }

    private static string? TryMatch(
        string leftValue,
        string rightValue,
        DiagnosisContradictionRule rule,
        out ConflictSeverity? severity)
    {
        if (Matches(leftValue, rightValue, rule.FirstDiagnosis, rule.SecondDiagnosis))
        {
            severity = rule.Severity;
            return rule.Summary;
        }

        severity = null;
        return null;
    }

    private static bool Matches(
        string leftValue,
        string rightValue,
        string ruleLeft,
        string ruleRight)
    {
        var normalizedLeft = Normalize(leftValue);
        var normalizedRight = Normalize(rightValue);

        return (normalizedLeft.Contains(ruleLeft, StringComparison.Ordinal)
                && normalizedRight.Contains(ruleRight, StringComparison.Ordinal))
            || (normalizedLeft.Contains(ruleRight, StringComparison.Ordinal)
                && normalizedRight.Contains(ruleLeft, StringComparison.Ordinal));
    }

    private async Task<IReadOnlyDictionary<Guid, PatientConflictPointProjection>> LoadPointIndexAsync(
        string patientId,
        CancellationToken cancellationToken)
    {
        var points = await LoadDataPointsAsync(patientId, cancellationToken);
        return points.ToDictionary(point => point.DataPointId);
    }

    private ClinicalConflictDto MapConflict(
        ClinicalConflict conflict,
        IReadOnlyDictionary<Guid, PatientConflictPointProjection> points)
    {
        return new ClinicalConflictDto(
            conflict.ConflictId,
            conflict.PatientId,
            conflict.ConflictType,
            conflict.Severity,
            conflict.DetectedAt,
            conflict.IsAcknowledged,
            conflict.AcknowledgedBy,
            SummaryFor(conflict.ConflictType, conflict.Severity),
            MapPoint(conflict.DataPointId_A, points),
            MapPoint(conflict.DataPointId_B, points));
    }

    private static ClinicalConflictPointDto MapPoint(
        Guid dataPointId,
        IReadOnlyDictionary<Guid, PatientConflictPointProjection> points)
    {
        if (points.TryGetValue(dataPointId, out var point))
        {
            return new ClinicalConflictPointDto(
                point.DataPointId,
                point.Category,
                point.FieldName,
                point.FieldValue,
                point.SourceDocumentId,
                point.SourceDocumentName,
                point.ExtractedAtUtc);
        }

        return new ClinicalConflictPointDto(
            dataPointId,
            DataCategory.Medication,
            string.Empty,
            string.Empty,
            Guid.Empty,
            "Unknown source document",
            DateTime.MinValue);
    }

    private static string SummaryFor(ConflictType conflictType, ConflictSeverity severity)
    {
        return conflictType switch
        {
            ConflictType.MedicationInteraction => severity == ConflictSeverity.Critical
                ? "Critical medication interaction detected."
                : "Medication interaction detected.",
            ConflictType.DiagnosisContradiction => severity == ConflictSeverity.Critical
                ? "Critical diagnosis contradiction detected."
                : "Diagnosis contradiction detected.",
            _ => "Clinical conflict detected.",
        };
    }

    private static string Normalize(string value)
    {
        var filtered = value.ToLowerInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray();
        return new string(filtered);
    }

    private sealed record PatientConflictPointProjection(
        Guid DataPointId,
        DataCategory Category,
        string FieldName,
        string FieldValue,
        DateTime ExtractedAtUtc,
        Guid SourceDocumentId,
        string SourceDocumentName);

    private sealed record ConflictCandidate(
        ConflictType ConflictType,
        ConflictSeverity Severity,
        PatientConflictPointProjection DataPointA,
        PatientConflictPointProjection DataPointB,
        string Summary);

    private readonly record struct ConflictKey(ConflictType ConflictType, Guid DataPointAId, Guid DataPointBId)
    {
        public static ConflictKey Create(ConflictType conflictType, Guid firstDataPointId, Guid secondDataPointId)
        {
            return firstDataPointId.CompareTo(secondDataPointId) <= 0
                ? new ConflictKey(conflictType, firstDataPointId, secondDataPointId)
                : new ConflictKey(conflictType, secondDataPointId, firstDataPointId);
        }
    }
}