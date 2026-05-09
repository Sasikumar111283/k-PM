using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.Documents.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

/// <summary>Projection of a single code suggestion for the staff code panel.</summary>
public sealed record MedicalCodeSuggestionDto(
    Guid SuggestionId,
    string PatientId,
    Guid SourceDocumentId,
    string? ProcessingRunId,
    string CodeType,
    string CodeValue,
    string CodeDescription,
    decimal ConfidenceScore,
    string ExtractedTextSnippet,
    bool IsLowConfidence,
    string StaffAction,
    string? StaffSubstituteCode,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    DateTime SuggestedAt);

/// <summary>Query result wrapper for the code suggestion panel.</summary>
public sealed record MedicalCodeSuggestionQueryResult(
    string PatientId,
    int TotalCount,
    int LowConfidenceCount,
    bool ManualCodingRequired,
    long ElapsedMs,
    IReadOnlyList<MedicalCodeSuggestionDto> Suggestions);

public interface ICodeSuggestionQueryService
{
    /// <summary>
    /// Retrieve all pending code suggestions for a patient, ordered by recency.
    /// Projects the <c>IsLowConfidence</c> annotation for the staff panel.
    /// </summary>
    Task<MedicalCodeSuggestionQueryResult> GetForPatientAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieve suggestions filtered by source document and optionally by processing run.
    /// </summary>
    Task<MedicalCodeSuggestionQueryResult> GetByDocumentAsync(
        string patientId,
        Guid sourceDocumentId,
        string? processingRunId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns trust-first review cards for SCR-018. Includes citation block, snippet truncation
    /// metadata, and processing-in-progress signal for skeleton rendering (AC-1–AC-4 / us_043).
    /// </summary>
    Task<CodeSuggestionReviewPanelResponse> GetReviewCardsAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the full, non-truncated extracted text snippet for a single suggestion.
    /// Used by the "Show more" expand control when <c>SnippetHasMore = true</c>.
    /// Returns null when the suggestion is not found.
    /// </summary>
    Task<string?> GetFullSnippetAsync(
        string patientId,
        Guid suggestionId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Queries and projects <see cref="MedicalCodeSuggestion"/> records for the staff code panel.
/// Computes <c>IsLowConfidence</c> as <c>ConfidenceScore &lt; 0.70</c>.
/// Computes <c>ManualCodingRequired</c> when zero suggestions remain for a patient.
/// </summary>
public sealed class CodeSuggestionQueryService : ICodeSuggestionQueryService
{
    private const decimal LowConfidenceThreshold = 0.70m;

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ICodeSuggestionCitationProjectionService _citationProjectionService;
    private readonly IClinicalDocumentService _documentService;
    private readonly ILogger<CodeSuggestionQueryService> _logger;

    public CodeSuggestionQueryService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ICodeSuggestionCitationProjectionService citationProjectionService,
        IClinicalDocumentService documentService,
        ILogger<CodeSuggestionQueryService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _citationProjectionService = citationProjectionService;
        _documentService = documentService;
        _logger = logger;
    }

    public async Task<MedicalCodeSuggestionQueryResult> GetForPatientAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var stopwatch = Stopwatch.StartNew();
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var rows = await dbContext.MedicalCodeSuggestions
            .AsNoTracking()
            .Where(s => s.PatientId == patientId)
            .OrderByDescending(s => s.SuggestedAt)
            .ThenBy(s => s.SuggestionId)
            .ToListAsync(cancellationToken);

        stopwatch.Stop();

        var suggestions = rows.Select(Project).ToList();
        var lowConfidenceCount = suggestions.Count(s => s.IsLowConfidence);
        var manualCodingRequired = suggestions.Count == 0;

        _logger.LogInformation(
            "Code suggestion query completed for PatientId={PatientId}. Total={Total}, LowConfidence={Low}, ElapsedMs={ElapsedMs}",
            patientId, suggestions.Count, lowConfidenceCount, stopwatch.ElapsedMilliseconds);

        return new MedicalCodeSuggestionQueryResult(
            PatientId: patientId,
            TotalCount: suggestions.Count,
            LowConfidenceCount: lowConfidenceCount,
            ManualCodingRequired: manualCodingRequired,
            ElapsedMs: stopwatch.ElapsedMilliseconds,
            Suggestions: suggestions);
    }

    public async Task<MedicalCodeSuggestionQueryResult> GetByDocumentAsync(
        string patientId,
        Guid sourceDocumentId,
        string? processingRunId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var stopwatch = Stopwatch.StartNew();
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var query = dbContext.MedicalCodeSuggestions
            .AsNoTracking()
            .Where(s => s.PatientId == patientId && s.SourceDocumentId == sourceDocumentId);

        if (!string.IsNullOrWhiteSpace(processingRunId))
        {
            query = query.Where(s => s.ProcessingRunId == processingRunId);
        }

        var rows = await query
            .OrderByDescending(s => s.SuggestedAt)
            .ThenBy(s => s.SuggestionId)
            .ToListAsync(cancellationToken);

        stopwatch.Stop();

        var suggestions = rows.Select(Project).ToList();
        var lowConfidenceCount = suggestions.Count(s => s.IsLowConfidence);
        var manualCodingRequired = suggestions.Count == 0;

        return new MedicalCodeSuggestionQueryResult(
            PatientId: patientId,
            TotalCount: suggestions.Count,
            LowConfidenceCount: lowConfidenceCount,
            ManualCodingRequired: manualCodingRequired,
            ElapsedMs: stopwatch.ElapsedMilliseconds,
            Suggestions: suggestions);
    }

    private static MedicalCodeSuggestionDto Project(Entities.MedicalCodeSuggestion s)
    {
        return new MedicalCodeSuggestionDto(
            SuggestionId: s.SuggestionId,
            PatientId: s.PatientId,
            SourceDocumentId: s.SourceDocumentId,
            ProcessingRunId: s.ProcessingRunId,
            CodeType: s.CodeType == MedicalCodeType.ICD10 ? "ICD10" : "CPT",
            CodeValue: s.CodeValue,
            CodeDescription: s.CodeDescription,
            ConfidenceScore: s.ConfidenceScore,
            ExtractedTextSnippet: s.ExtractedTextSnippet,
            IsLowConfidence: s.ConfidenceScore < LowConfidenceThreshold,
            StaffAction: s.StaffAction.ToString(),
            StaffSubstituteCode: s.StaffSubstituteCode,
            ReviewedBy: s.ReviewedBy,
            ReviewedAt: s.ReviewedAt,
            SuggestedAt: s.SuggestedAt);
    }

    public async Task<CodeSuggestionReviewPanelResponse> GetReviewCardsAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        var stopwatch = Stopwatch.StartNew();
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var rows = await dbContext.MedicalCodeSuggestions
            .AsNoTracking()
            .Where(s => s.PatientId == patientId)
            .OrderByDescending(s => s.SuggestedAt)
            .ThenBy(s => s.SuggestionId)
            .ToListAsync(cancellationToken);

        // Resolve citation documents in one round-trip — includes deleted-source (null) entries.
        var citationDocs = await _citationProjectionService.ResolveCitationDocumentsAsync(
            rows.Select(r => r.SourceDocumentId),
            cancellationToken);

        // Determine pipeline loading state for skeleton signal (AC-4).
        var processingState = await _documentService.GetPatientProcessingStateAsync(patientId, cancellationToken);
        bool loadingInProgress = processingState.ProcessingInProgress;

        var cards = rows
            .Select(r => _citationProjectionService.Project(
                r,
                citationDocs.TryGetValue(r.SourceDocumentId, out var doc) ? doc : null,
                loadingInProgress))
            .ToList();

        stopwatch.Stop();

        var pendingCount = cards.Count(c => c.ReviewAction.IsPending);
        var lowConfidenceCount = cards.Count(c => c.IsLowConfidence);
        var manualCodingRequired = cards.Count == 0;

        _logger.LogInformation(
            "SCR-018 review card query completed. PatientId={PatientId}, Total={Total}, Pending={Pending}, LowConfidence={Low}, LoadingInProgress={Loading}, ElapsedMs={ElapsedMs}",
            patientId, cards.Count, pendingCount, lowConfidenceCount, loadingInProgress, stopwatch.ElapsedMilliseconds);

        return new CodeSuggestionReviewPanelResponse
        {
            PatientId = patientId,
            TotalCount = cards.Count,
            PendingCount = pendingCount,
            LowConfidenceCount = lowConfidenceCount,
            ManualCodingRequired = manualCodingRequired,
            SuggestionsLoadingInProgress = loadingInProgress,
            ElapsedMs = stopwatch.ElapsedMilliseconds,
            Cards = cards,
        };
    }

    public async Task<string?> GetFullSnippetAsync(
        string patientId,
        Guid suggestionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var snippet = await dbContext.MedicalCodeSuggestions
            .AsNoTracking()
            .Where(s => s.PatientId == patientId && s.SuggestionId == suggestionId)
            .Select(s => s.ExtractedTextSnippet)
            .FirstOrDefaultAsync(cancellationToken);

        return snippet;
    }
}
