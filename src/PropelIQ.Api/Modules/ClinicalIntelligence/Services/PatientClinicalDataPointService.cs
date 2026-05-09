using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Models;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public sealed record ClinicalDataPointInput(
    DataCategory Category,
    string FieldName,
    string FieldValue,
    DateTime ExtractedAtUtc);

public sealed record PatientClinicalDataPointSnapshot(
    Guid DataPointId,
    Guid SourceDocumentId,
    DataCategory Category,
    string FieldName,
    string FieldValue,
    DateTime ExtractedAtUtc,
    bool HasEmbedding);

public sealed record Patient360DataPointProjection(
    Guid DataPointId,
    Guid SourceDocumentId,
    DataCategory Category,
    string FieldName,
    string FieldValue,
    DateTime ExtractedAtUtc,
    bool IsDedupPending,
    string SourceDocumentName,
    string SourceUploadedBy);

public interface IPatientClinicalDataPointService
{
    Task<int> ReplaceForDocumentAsync(
        string patientId,
        Guid sourceDocumentId,
        IReadOnlyList<ClinicalDataPointInput> items,
        CancellationToken cancellationToken = default);

    Task<int> CountForPatientAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientClinicalDataPointSnapshot>> GetCategoryChunkAsync(
        string patientId,
        DataCategory category,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<int> ApplyDuplicateChainAsync(
        string patientId,
        IReadOnlyDictionary<Guid, Guid> duplicateToCanonical,
        IReadOnlyCollection<Guid> pendingDedupDataPointIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryAggregationStatistics>> GetCategoryStatisticsAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, Guid>> GetExistingDuplicatePointersAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, Guid>> GetSourceDocumentIndexAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<int> CountPendingDedupAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Patient360DataPointProjection>> GetNonDuplicateProjectionAsync(
        string patientId,
        CancellationToken cancellationToken = default);
}

public sealed class PatientClinicalDataPointService : IPatientClinicalDataPointService
{
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;

    public PatientClinicalDataPointService(IDbContextFactory<PropelIQDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<int> ReplaceForDocumentAsync(
        string patientId,
        Guid sourceDocumentId,
        IReadOnlyList<ClinicalDataPointInput> items,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentNullException.ThrowIfNull(items);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var existing = await dbContext.PatientClinicalDataPoints
            .Where(row => row.PatientId == patientId && row.SourceDocumentId == sourceDocumentId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
        {
            dbContext.PatientClinicalDataPoints.RemoveRange(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (items.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return 0;
        }

        var bestByKey = new Dictionary<string, ClinicalDataPointInput>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var normalizedFieldName = item.FieldName.Trim();
            var normalizedFieldValue = item.FieldValue.Trim();
            if (string.IsNullOrWhiteSpace(normalizedFieldName) || string.IsNullOrWhiteSpace(normalizedFieldValue))
            {
                continue;
            }

            var key = $"{item.Category}|{normalizedFieldName}|{normalizedFieldValue}";
            bestByKey[key] = item with
            {
                FieldName = normalizedFieldName,
                FieldValue = normalizedFieldValue,
            };
        }

        var rows = bestByKey.Values.Select(item => new PatientClinicalDataPoint
        {
            DataPointId = Guid.NewGuid(),
            PatientId = patientId,
            SourceDocumentId = sourceDocumentId,
            Category = item.Category,
            FieldName = item.FieldName,
            FieldValue = item.FieldValue,
            IsDuplicate = false,
            IsDedupPending = false,
            MergedIntoDataPointId = null,
            ExtractedAt = item.ExtractedAtUtc,
        }).ToList();

        if (rows.Count > 0)
        {
            await dbContext.PatientClinicalDataPoints.AddRangeAsync(rows, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return rows.Count;
    }

    public async Task<int> CountForPatientAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PatientClinicalDataPointSnapshot>> GetCategoryChunkAsync(
        string patientId,
        DataCategory category,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfLessThan(take, 1);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId && row.Category == category)
            .OrderByDescending(row => row.ExtractedAt)
            .ThenBy(row => row.DataPointId)
            .Skip(skip)
            .Take(take)
            .Select(row => new PatientClinicalDataPointSnapshot(
                row.DataPointId,
                row.SourceDocumentId,
                row.Category,
                row.FieldName,
                row.FieldValue,
                row.ExtractedAt,
                row.Embedding != null))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> ApplyDuplicateChainAsync(
        string patientId,
        IReadOnlyDictionary<Guid, Guid> duplicateToCanonical,
        IReadOnlyCollection<Guid> pendingDedupDataPointIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentNullException.ThrowIfNull(duplicateToCanonical);
        ArgumentNullException.ThrowIfNull(pendingDedupDataPointIds);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var rows = await dbContext.PatientClinicalDataPoints
            .Where(row => row.PatientId == patientId)
            .ToListAsync(cancellationToken);

        var byId = rows.ToDictionary(row => row.DataPointId);
        foreach (var row in rows)
        {
            row.IsDuplicate = false;
            row.IsDedupPending = false;
            row.MergedIntoDataPointId = null;
        }

        var pendingSet = new HashSet<Guid>(pendingDedupDataPointIds);
        foreach (var row in rows)
        {
            if (pendingSet.Contains(row.DataPointId))
            {
                row.IsDedupPending = true;
            }
        }

        var linkedCount = 0;
        foreach (var pair in duplicateToCanonical)
        {
            if (!byId.TryGetValue(pair.Key, out var duplicateRow)
                || !byId.ContainsKey(pair.Value)
                || pair.Key == pair.Value)
            {
                continue;
            }

            duplicateRow.IsDuplicate = true;
            duplicateRow.MergedIntoDataPointId = pair.Value;
            linkedCount++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return linkedCount;
    }

    public async Task<IReadOnlyList<CategoryAggregationStatistics>> GetCategoryStatisticsAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var grouped = await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId)
            .GroupBy(row => row.Category)
            .Select(group => new
            {
                Category = group.Key,
                TotalCount = group.Count(),
                DuplicateCount = group.Count(row => row.IsDuplicate),
            })
            .ToListAsync(cancellationToken);

        return grouped
            .Select(entry => new CategoryAggregationStatistics(
                entry.Category,
                entry.TotalCount,
                entry.DuplicateCount))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> GetExistingDuplicatePointersAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pairs = await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row =>
                row.PatientId == patientId
                && row.IsDuplicate
                && row.MergedIntoDataPointId != null)
            .Select(row => new
            {
                row.DataPointId,
                Canonical = row.MergedIntoDataPointId!.Value,
            })
            .ToListAsync(cancellationToken);

        return pairs.ToDictionary(pair => pair.DataPointId, pair => pair.Canonical);
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> GetSourceDocumentIndexAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var pairs = await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId)
            .Select(row => new
            {
                row.DataPointId,
                row.SourceDocumentId,
            })
            .ToListAsync(cancellationToken);

        return pairs.ToDictionary(pair => pair.DataPointId, pair => pair.SourceDocumentId);
    }

    public async Task<int> CountPendingDedupAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId && row.IsDedupPending)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Patient360DataPointProjection>> GetNonDuplicateProjectionAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.PatientClinicalDataPoints
            .AsNoTracking()
            .Where(row => row.PatientId == patientId && !row.IsDuplicate)
            .OrderByDescending(row => row.ExtractedAt)
            .ThenBy(row => row.DataPointId)
            .Select(row => new Patient360DataPointProjection(
                row.DataPointId,
                row.SourceDocumentId,
                row.Category,
                row.FieldName,
                row.FieldValue,
                row.ExtractedAt,
                row.IsDedupPending,
                row.SourceDocument.FileName,
                row.SourceDocument.UploadedBy))
            .ToListAsync(cancellationToken);
    }
}
