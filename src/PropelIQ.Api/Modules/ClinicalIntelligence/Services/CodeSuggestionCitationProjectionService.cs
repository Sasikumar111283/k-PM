using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

/// <summary>
/// Builds the trust-first citation block for each code suggestion card.
/// Handles:
/// - Deleted-source fallback: returns "Source document no longer available" (us_043 edge case).
/// - Snippet truncation: preview capped at 500 chars; full snippet served via a separate endpoint (us_043 edge case).
/// - PHI-safe structured logging: citation anomalies are logged without leaking extracted text.
/// </summary>
public interface ICodeSuggestionCitationProjectionService
{
    /// <summary>
    /// Projects a single <see cref="MedicalCodeSuggestion"/> into a
    /// <see cref="CodeSuggestionReviewCardDto"/> with a fully populated citation block.
    /// </summary>
    /// <param name="suggestion">The suggestion entity (loaded with navigation properties).</param>
    /// <param name="sourceDocument">The related source document, or null when deleted.</param>
    /// <param name="suggestionsLoadingInProgress">Pipeline loading flag for skeleton state (AC-4).</param>
    CodeSuggestionReviewCardDto Project(
        MedicalCodeSuggestion suggestion,
        ClinicalDocument? sourceDocument,
        bool suggestionsLoadingInProgress);

    /// <summary>
    /// Resolves citation metadata for a batch of suggestions in a single DB round-trip.
    /// Returns a dictionary keyed by <c>SourceDocumentId</c>.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, ClinicalDocument?>> ResolveCitationDocumentsAsync(
        IEnumerable<Guid> sourceDocumentIds,
        CancellationToken cancellationToken = default);
}

public sealed class CodeSuggestionCitationProjectionService : ICodeSuggestionCitationProjectionService
{
    private const int SnippetPreviewMaxLength = 500;
    private const string DeletedSourceFallbackText = "Source document no longer available";

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<CodeSuggestionCitationProjectionService> _logger;

    public CodeSuggestionCitationProjectionService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<CodeSuggestionCitationProjectionService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public CodeSuggestionReviewCardDto Project(
        MedicalCodeSuggestion suggestion,
        ClinicalDocument? sourceDocument,
        bool suggestionsLoadingInProgress)
    {
        var citation = BuildCitationBlock(suggestion, sourceDocument);
        var reviewAction = BuildReviewActionState(suggestion);

        return new CodeSuggestionReviewCardDto
        {
            SuggestionId = suggestion.SuggestionId,
            PatientId = suggestion.PatientId,
            CodeType = suggestion.CodeType == MedicalCodeType.ICD10 ? "ICD10" : "CPT",
            CodeValue = suggestion.CodeValue,
            CodeDescription = suggestion.CodeDescription,
            ConfidenceScore = suggestion.ConfidenceScore,
            IsLowConfidence = suggestion.ConfidenceScore < 0.70m,
            Citation = citation,
            ReviewAction = reviewAction,
            SuggestionsLoadingInProgress = suggestionsLoadingInProgress,
            SuggestedAt = suggestion.SuggestedAt,
            ProcessingRunId = suggestion.ProcessingRunId,
        };
    }

    public async Task<IReadOnlyDictionary<Guid, ClinicalDocument?>> ResolveCitationDocumentsAsync(
        IEnumerable<Guid> sourceDocumentIds,
        CancellationToken cancellationToken = default)
    {
        var ids = sourceDocumentIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, ClinicalDocument?>();
        }

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var found = await dbContext.ClinicalDocuments
            .AsNoTracking()
            .Where(d => ids.Contains(d.DocumentId))
            .Select(d => new { d.DocumentId, d.FileName, d.ProcessingStatus, d.UploadedAt })
            .ToListAsync(cancellationToken);

        // Build result dict — include null entries for document IDs that were not found (deleted).
        var result = new Dictionary<Guid, ClinicalDocument?>();
        foreach (var id in ids)
        {
            var match = found.FirstOrDefault(f => f.DocumentId == id);
            if (match is null)
            {
                result[id] = null;
                _logger.LogWarning(
                    "Citation resolution: source document not found for SourceDocumentId={SourceDocumentId}. " +
                    "Suggestion will render with deleted-source fallback text.",
                    id);
            }
            else
            {
                // Reconstruct a projection-only ClinicalDocument to avoid loading PHI fields.
                result[id] = new ClinicalDocument
                {
                    DocumentId = match.DocumentId,
                    FileName = match.FileName,
                    ProcessingStatus = match.ProcessingStatus,
                    UploadedAt = match.UploadedAt,
                };
            }
        }

        return result;
    }

    private CodeSuggestionCitationBlock BuildCitationBlock(
        MedicalCodeSuggestion suggestion,
        ClinicalDocument? sourceDocument)
    {
        bool isSourceAvailable = sourceDocument is not null;
        string sourceReference = isSourceAvailable
            ? sourceDocument!.FileName
            : DeletedSourceFallbackText;

        if (!isSourceAvailable)
        {
            _logger.LogWarning(
                "Citation fallback triggered: source document deleted. " +
                "SuggestionId={SuggestionId}, SourceDocumentId={SourceDocumentId}",
                suggestion.SuggestionId,
                suggestion.SourceDocumentId);
        }

        var (snippetPreview, snippetHasMore) = TruncateSnippet(
            suggestion.ExtractedTextSnippet,
            suggestion.SuggestionId);

        string? fullSnippetEndpoint = snippetHasMore
            ? $"/api/v1/patients/{suggestion.PatientId}/code-suggestions/{suggestion.SuggestionId}/snippet"
            : null;

        return new CodeSuggestionCitationBlock
        {
            SourceDocumentId = isSourceAvailable ? suggestion.SourceDocumentId : null,
            SourceReference = sourceReference,
            IsSourceAvailable = isSourceAvailable,
            SnippetPreview = snippetPreview,
            SnippetHasMore = snippetHasMore,
            FullSnippetLength = suggestion.ExtractedTextSnippet?.Length ?? 0,
            FullSnippetEndpoint = fullSnippetEndpoint,
        };
    }

    private (string Preview, bool HasMore) TruncateSnippet(string? rawSnippet, Guid suggestionId)
    {
        if (string.IsNullOrEmpty(rawSnippet))
        {
            return (string.Empty, false);
        }

        if (rawSnippet.Length <= SnippetPreviewMaxLength)
        {
            return (rawSnippet, false);
        }

        _logger.LogInformation(
            "Snippet truncation applied: full length={FullLength}, preview capped at {Cap} chars. SuggestionId={SuggestionId}",
            rawSnippet.Length,
            SnippetPreviewMaxLength,
            suggestionId);

        return (rawSnippet[..SnippetPreviewMaxLength], true);
    }

    private static CodeSuggestionReviewActionState BuildReviewActionState(MedicalCodeSuggestion suggestion)
    {
        return new CodeSuggestionReviewActionState
        {
            StaffAction = suggestion.StaffAction.ToString(),
            IsPending = suggestion.StaffAction == StaffCodeAction.Pending,
            StaffSubstituteCode = suggestion.StaffSubstituteCode,
            ReviewedBy = suggestion.ReviewedBy,
            ReviewedAt = suggestion.ReviewedAt,
        };
    }
}
