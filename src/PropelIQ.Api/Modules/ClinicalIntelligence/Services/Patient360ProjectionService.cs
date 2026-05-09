using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.ClinicalIntelligence.Models;
using PropelIQ.Api.Modules.Documents.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IPatient360ProjectionService
{
    Task<Patient360TabbedDto> BuildAsync(
        string patientId,
        CancellationToken cancellationToken = default);
}

public sealed class Patient360ProjectionService : IPatient360ProjectionService
{
    private const string DefaultEmptyStateMessage =
        "No clinical data extracted yet - upload PDF documents to populate this view.";

    private readonly IPatientClinicalDataPointService _dataPointService;
    private readonly IClinicalSourceReferenceProjectionService _sourceReferenceProjectionService;
    private readonly IClinicalDocumentService _clinicalDocumentService;

    public Patient360ProjectionService(
        IPatientClinicalDataPointService dataPointService,
        IClinicalSourceReferenceProjectionService sourceReferenceProjectionService,
        IClinicalDocumentService clinicalDocumentService)
    {
        _dataPointService = dataPointService;
        _sourceReferenceProjectionService = sourceReferenceProjectionService;
        _clinicalDocumentService = clinicalDocumentService;
    }

    public async Task<Patient360TabbedDto> BuildAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var totalCountTask = _dataPointService.CountForPatientAsync(patientId, cancellationToken);
        var pendingCountTask = _dataPointService.CountPendingDedupAsync(patientId, cancellationToken);
        var projectionTask = _dataPointService.GetNonDuplicateProjectionAsync(patientId, cancellationToken);
        var statsTask = _dataPointService.GetCategoryStatisticsAsync(patientId, cancellationToken);
        var pointersTask = _dataPointService.GetExistingDuplicatePointersAsync(patientId, cancellationToken);
        var sourceIndexTask = _dataPointService.GetSourceDocumentIndexAsync(patientId, cancellationToken);
        var processingStateTask = _clinicalDocumentService.GetPatientProcessingStateAsync(patientId, cancellationToken);

        await Task.WhenAll(
            totalCountTask,
            pendingCountTask,
            projectionTask,
            statsTask,
            pointersTask,
            sourceIndexTask,
            processingStateTask);

        var totalCount = totalCountTask.Result;
        var pendingCount = pendingCountTask.Result;
        var projections = projectionTask.Result;
        var categoryStats = statsTask.Result;
        var duplicatePointers = pointersTask.Result;
        var sourceDocumentIndex = sourceIndexTask.Result;
        var processingState = processingStateTask.Result;

        var canonicalRefs = _sourceReferenceProjectionService.Project(duplicatePointers, sourceDocumentIndex);
        var sourceIdsByCanonical = canonicalRefs.ToDictionary(
            entry => entry.CanonicalDataPointId,
            entry => entry.SourceDocumentIds);

        var items = projections
            .Select(item =>
            {
                var reviewStatus = ResolveReviewStatus(patientId, item);
                var relatedSourceIds = sourceIdsByCanonical.TryGetValue(item.DataPointId, out var ids)
                    ? ids
                    : [item.SourceDocumentId];

                return new Patient360TabItemDto(
                    DataPointId: item.DataPointId,
                    Category: Patient360CategoryNames.ToDisplayName(item.Category),
                    FieldName: item.FieldName,
                    FieldValue: item.FieldValue,
                    ExtractedAtUtc: item.ExtractedAtUtc,
                    ReviewStatus: reviewStatus,
                    ReviewStatusLabel: ToStatusLabel(reviewStatus),
                    Citation: new Patient360CitationDto(
                        SourceDocumentId: item.SourceDocumentId,
                        SourceDocumentName: item.SourceDocumentName,
                        ExtractedTextSnippet: item.FieldValue,
                        RelatedSourceDocumentIds: relatedSourceIds));
            })
            .ToList();

        var grouped = items
            .GroupBy(item => item.Category)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Patient360TabItemDto>)group.ToList());

        var summaries = categoryStats
            .Select(stat => new Patient360CategorySummaryDto(
                Category: Patient360CategoryNames.ToDisplayName(stat.Category),
                TotalCount: stat.TotalCount,
                DuplicateCount: stat.DuplicateCount))
            .OrderBy(summary => summary.Category)
            .ToList();

        var hasNoProcessedData = !processingState.HasCompletedDocuments;
        var emptyStateMessage = hasNoProcessedData ? DefaultEmptyStateMessage : string.Empty;

        return new Patient360TabbedDto(
            PatientId: patientId,
            RefreshedAtUtc: DateTime.UtcNow,
            TotalDataPointCount: totalCount,
            DuplicateLinksApplied: duplicatePointers.Count,
            PendingDedupCount: pendingCount,
            MaxDedupChainDepth: ComputeMaxChainDepth(duplicatePointers),
            ProcessingInProgress: processingState.ProcessingInProgress,
            Categories: summaries,
            Vitals: BuildTab("Vitals", grouped, emptyStateMessage),
            Medications: BuildTab("Medications", grouped, emptyStateMessage),
            Diagnoses: BuildTab("Diagnoses", grouped, emptyStateMessage),
            Allergies: BuildTab("Allergies", grouped, emptyStateMessage),
            DataPoints: items);
    }

    private static Patient360ReviewStatus ResolveReviewStatus(
        string patientId,
        Patient360DataPointProjection projection)
    {
        if (projection.IsDedupPending)
        {
            return Patient360ReviewStatus.Unreviewed;
        }

        if (!string.Equals(projection.SourceUploadedBy, patientId, StringComparison.OrdinalIgnoreCase))
        {
            return Patient360ReviewStatus.Confirmed;
        }

        return Patient360ReviewStatus.AiUnreviewed;
    }

    private static string ToStatusLabel(Patient360ReviewStatus reviewStatus) => reviewStatus switch
    {
        Patient360ReviewStatus.AiUnreviewed => "AI",
        Patient360ReviewStatus.Confirmed => "Confirmed",
        Patient360ReviewStatus.Unreviewed => "Unreviewed",
        _ => "Unreviewed",
    };

    private static Patient360CategoryTabDto BuildTab(
        string category,
        IReadOnlyDictionary<string, IReadOnlyList<Patient360TabItemDto>> grouped,
        string emptyStateMessage)
    {
        var items = grouped.TryGetValue(category, out var value)
            ? value
            : [];

        return new Patient360CategoryTabDto(
            Category: category,
            TotalCount: items.Count,
            Items: items,
            EmptyStateMessage: items.Count == 0 ? emptyStateMessage : string.Empty);
    }

    private static int ComputeMaxChainDepth(IReadOnlyDictionary<Guid, Guid> duplicateToCanonical)
    {
        var maxDepth = 0;
        foreach (var entry in duplicateToCanonical)
        {
            var depth = 0;
            var current = entry.Key;
            var visited = new HashSet<Guid>();

            while (duplicateToCanonical.TryGetValue(current, out var next)
                   && current != next
                   && visited.Add(current))
            {
                depth++;
                current = next;
            }

            if (depth > maxDepth)
            {
                maxDepth = depth;
            }
        }

        return maxDepth;
    }
}