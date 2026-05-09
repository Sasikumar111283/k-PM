using Hangfire;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Jobs;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.ClinicalIntelligence.Models;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IClinicalDataAggregationService
{
    Task<AggregatedClinicalProfileDto> AggregatePatientAsync(
        string patientId,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDataAggregationService : IClinicalDataAggregationService
{
    private const int AggregationChunkSize = 100;

    private readonly IPatientClinicalDataPointService _dataPointService;
    private readonly IClinicalDeduplicationService _deduplicationService;
    private readonly IClinicalSourceReferenceProjectionService _sourceReferenceProjectionService;
    private readonly IClinicalSimilarityClient _similarityClient;
    private readonly IPatientProfileRefreshService _profileRefreshService;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<ClinicalDataAggregationService> _logger;

    public ClinicalDataAggregationService(
        IPatientClinicalDataPointService dataPointService,
        IClinicalDeduplicationService deduplicationService,
        IClinicalSourceReferenceProjectionService sourceReferenceProjectionService,
        IClinicalSimilarityClient similarityClient,
        IPatientProfileRefreshService profileRefreshService,
        IBackgroundJobClient backgroundJobClient,
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<ClinicalDataAggregationService> logger)
    {
        _dataPointService = dataPointService;
        _deduplicationService = deduplicationService;
        _sourceReferenceProjectionService = sourceReferenceProjectionService;
        _similarityClient = similarityClient;
        _profileRefreshService = profileRefreshService;
        _backgroundJobClient = backgroundJobClient;
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task<AggregatedClinicalProfileDto> AggregatePatientAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var totalDataPointCount = await _dataPointService.CountForPatientAsync(patientId, cancellationToken);
        var processedDocumentCount = await CountProcessedDocumentsAsync(patientId, cancellationToken);

        if (totalDataPointCount == 0)
        {
            await _profileRefreshService.RefreshAsync(patientId, cancellationToken);
            return new AggregatedClinicalProfileDto(
                PatientId: patientId,
                ProcessedDocumentCount: processedDocumentCount,
                TotalDataPointCount: 0,
                DuplicateLinksApplied: 0,
                PossibleDuplicateCount: 0,
                PendingDedupCount: 0,
                ChunkSize: AggregationChunkSize,
                ChunksProcessed: 0,
                MaxDedupChainDepth: 0,
                RefreshedAtUtc: DateTime.UtcNow,
                Categories: [],
                CanonicalSourceReferences: [],
                PendingDedupItems: []);
        }

        if (processedDocumentCount < 2 && totalDataPointCount < 2)
        {
            await _profileRefreshService.RefreshAsync(patientId, cancellationToken);
            return new AggregatedClinicalProfileDto(
                PatientId: patientId,
                ProcessedDocumentCount: processedDocumentCount,
                TotalDataPointCount: totalDataPointCount,
                DuplicateLinksApplied: 0,
                PossibleDuplicateCount: 0,
                PendingDedupCount: 0,
                ChunkSize: AggregationChunkSize,
                ChunksProcessed: 0,
                MaxDedupChainDepth: 0,
                RefreshedAtUtc: DateTime.UtcNow,
                Categories: await BuildCategorySummariesAsync(patientId, cancellationToken),
                CanonicalSourceReferences: [],
                PendingDedupItems: []);
        }

        if (totalDataPointCount > 1000)
        {
            _logger.LogInformation(
                "Large patient profile detected for aggregation. PatientId={PatientId}, DataPointCount={DataPointCount}, ChunkSize={ChunkSize}",
                patientId,
                totalDataPointCount,
                AggregationChunkSize);
        }

        var duplicateToCanonical = (await _dataPointService.GetExistingDuplicatePointersAsync(patientId, cancellationToken))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        var possibleDuplicates = new List<PossibleDuplicateReviewItem>();
        var pendingItems = new List<ClinicalDedupPendingItemDto>();
        var chunksProcessed = 0;
        var maxChainDepth = 0;

        foreach (var category in Enum.GetValues<DataCategory>())
        {
            var skip = 0;
            while (true)
            {
                var chunk = await _dataPointService.GetCategoryChunkAsync(
                    patientId,
                    category,
                    skip,
                    AggregationChunkSize,
                    cancellationToken);

                if (chunk.Count == 0)
                {
                    break;
                }

                chunksProcessed++;

                var evaluableChunk = chunk.Where(item => item.HasEmbedding).ToList();
                var scoreResult = evaluableChunk.Count >= 2
                    ? await _similarityClient.ScoreAsync(patientId, evaluableChunk, cancellationToken)
                    : new ClinicalSimilarityScoreBatchResult(
                        DuplicateLinks: [],
                        PossibleDuplicates: [],
                        ChunksProcessed: 0,
                        ValidationPassed: true,
                        Status: "completed",
                        Code: "SKIPPED_INSUFFICIENT_EMBEDDINGS",
                        Message: "Similarity scoring skipped because evaluable candidates were fewer than two.");

                var dedupResult = _deduplicationService.Enforce(
                    duplicateToCanonical,
                    chunk,
                    scoreResult);

                duplicateToCanonical = dedupResult.DuplicateToCanonical
                    .ToDictionary(pair => pair.Key, pair => pair.Value);

                pendingItems.AddRange(dedupResult.PendingItems);

                possibleDuplicates.AddRange(
                    dedupResult.PossibleDuplicates.Select(candidate => new PossibleDuplicateReviewItem(
                        Category: candidate.Category,
                        LeftDataPointId: candidate.LeftDataPointId,
                        RightDataPointId: candidate.RightDataPointId,
                        CosineSimilarity: candidate.CosineSimilarity,
                        Label: candidate.Label)));

                if (dedupResult.MaxChainDepth > maxChainDepth)
                {
                    maxChainDepth = dedupResult.MaxChainDepth;
                }

                skip += chunk.Count;
            }
        }

        var normalized = duplicateToCanonical;
        var duplicateLinksApplied = await _dataPointService.ApplyDuplicateChainAsync(
            patientId,
            normalized,
            pendingItems.Select(item => item.DataPointId).Distinct().ToArray(),
            cancellationToken);

        var sourceIndex = await _dataPointService.GetSourceDocumentIndexAsync(patientId, cancellationToken);
        var sourceReferences = _sourceReferenceProjectionService.Project(normalized, sourceIndex);

        await _profileRefreshService.RefreshAsync(patientId, cancellationToken);

        _backgroundJobClient.Enqueue<IClinicalConflictDetectionJob>(
            job => job.ExecuteAsync(patientId, null, CancellationToken.None));

        return new AggregatedClinicalProfileDto(
            PatientId: patientId,
            ProcessedDocumentCount: processedDocumentCount,
            TotalDataPointCount: totalDataPointCount,
            DuplicateLinksApplied: duplicateLinksApplied,
            PossibleDuplicateCount: possibleDuplicates.Count,
            PendingDedupCount: pendingItems.Count,
            ChunkSize: AggregationChunkSize,
            ChunksProcessed: chunksProcessed,
            MaxDedupChainDepth: maxChainDepth,
            RefreshedAtUtc: DateTime.UtcNow,
            Categories: await BuildCategorySummariesAsync(patientId, cancellationToken),
            CanonicalSourceReferences: sourceReferences,
            PendingDedupItems: pendingItems
                .DistinctBy(item => item.DataPointId)
                .ToList());
    }

    private async Task<int> CountProcessedDocumentsAsync(string patientId, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.ClinicalDocuments
            .AsNoTracking()
            .Where(document =>
                document.PatientId == patientId
                && document.ProcessingStatus == DocumentProcessingStatus.Completed)
            .CountAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<AggregatedCategorySummaryDto>> BuildCategorySummariesAsync(
        string patientId,
        CancellationToken cancellationToken)
    {
        var stats = await _dataPointService.GetCategoryStatisticsAsync(patientId, cancellationToken);
        return stats
            .Select(entry => new AggregatedCategorySummaryDto(
                Category: entry.Category,
                TotalCount: entry.TotalCount,
                DuplicateCount: entry.DuplicateCount))
            .ToList();
    }

}
