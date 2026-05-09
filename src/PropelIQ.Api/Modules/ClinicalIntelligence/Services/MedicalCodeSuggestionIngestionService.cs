using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.ClinicalIntelligence.Validators;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

/// <summary>Result of a batch ingestion operation.</summary>
public sealed record MedicalCodeSuggestionIngestionResult(
    string PatientId,
    Guid SourceDocumentId,
    string? ProcessingRunId,
    int AcceptedCount,
    int DuplicatesSkippedCount,
    int SchemaInvalidDiscardedCount,
    bool ManualCodingRequired,
    long ElapsedMs,
    IReadOnlyList<MedicalCodeSuggestionDiscardedItem> Discarded);

/// <summary>Describes a single item discarded during ingestion and the reason.</summary>
public sealed record MedicalCodeSuggestionDiscardedItem(
    string CodeType,
    string CodeValue,
    string Reason);

public interface IMedicalCodeSuggestionIngestionService
{
    /// <summary>
    /// Validate, deduplicate, and persist a batch of code suggestions.
    /// The operation is idempotent: re-submitting the same run produces no additional rows.
    /// </summary>
    Task<MedicalCodeSuggestionIngestionResult> IngestAsync(
        string patientId,
        UpsertMedicalCodeSuggestionRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Orchestrates schema validation, idempotency enforcement, and batch persistence
/// for ICD-10 and CPT code suggestions emitted by the AI sidecar.
///
/// Idempotency key: (PatientId, SourceDocumentId, CodeType, CodeValue, ProcessingRunId).
/// Schema-invalid items are discarded and logged; valid items are inserted transactionally.
/// No partial commits: the batch either fully succeeds or rolls back.
/// </summary>
public sealed class MedicalCodeSuggestionIngestionService : IMedicalCodeSuggestionIngestionService
{
    private const decimal LowConfidenceThreshold = 0.70m;

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<MedicalCodeSuggestionIngestionService> _logger;

    public MedicalCodeSuggestionIngestionService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<MedicalCodeSuggestionIngestionService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task<MedicalCodeSuggestionIngestionResult> IngestAsync(
        string patientId,
        UpsertMedicalCodeSuggestionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentNullException.ThrowIfNull(request);

        var stopwatch = Stopwatch.StartNew();
        var suggestedAt = DateTime.UtcNow;
        var discarded = new List<MedicalCodeSuggestionDiscardedItem>();
        var toInsert = new List<MedicalCodeSuggestion>();

        // Phase 1: per-item schema validation
        foreach (var item in request.Suggestions)
        {
            if (!MedicalCodeSuggestionPayloadValidator.TryValidate(item, out var failures))
            {
                var reason = string.Join("; ", failures);
                _logger.LogWarning(
                    "Code suggestion discarded due to schema validation failure. " +
                    "PatientId={PatientId}, CodeType={CodeType}, CodeValue={CodeValue}, Reason={Reason}",
                    patientId, item.CodeType, item.CodeValue, reason);

                discarded.Add(new MedicalCodeSuggestionDiscardedItem(item.CodeType, item.CodeValue, reason));
                continue;
            }

            MedicalCodeSuggestionPayloadValidator.TryParseCodeType(item.CodeType, out var parsedCodeType);

            toInsert.Add(new MedicalCodeSuggestion
            {
                SuggestionId = Guid.NewGuid(),
                PatientId = patientId,
                SourceDocumentId = request.SourceDocumentId,
                ProcessingRunId = request.ProcessingRunId,
                CodeType = parsedCodeType,
                CodeValue = item.CodeValue.Trim(),
                CodeDescription = item.CodeDescription.Trim(),
                ConfidenceScore = item.ConfidenceScore,
                ExtractedTextSnippet = item.ExtractedTextSnippet.Trim(),
                StaffAction = StaffCodeAction.Pending,
                SuggestedAt = suggestedAt,
            });
        }

        if (toInsert.Count == 0)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                "All suggestion items were discarded for PatientId={PatientId}, SourceDocumentId={SourceDocumentId}. " +
                "ManualCodingRequired=true. DiscardedCount={Count}",
                patientId, request.SourceDocumentId, discarded.Count);

            return new MedicalCodeSuggestionIngestionResult(
                PatientId: patientId,
                SourceDocumentId: request.SourceDocumentId,
                ProcessingRunId: request.ProcessingRunId,
                AcceptedCount: 0,
                DuplicatesSkippedCount: 0,
                SchemaInvalidDiscardedCount: discarded.Count,
                ManualCodingRequired: true,
                ElapsedMs: stopwatch.ElapsedMilliseconds,
                Discarded: discarded);
        }

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Phase 2: load existing idempotency keys for this run to prevent duplicate inserts
        var duplicatesSkipped = 0;
        var filteredInserts = toInsert;

        if (!string.IsNullOrWhiteSpace(request.ProcessingRunId))
        {
            var existingKeys = await dbContext.MedicalCodeSuggestions
                .AsNoTracking()
                .Where(s =>
                    s.PatientId == patientId
                    && s.SourceDocumentId == request.SourceDocumentId
                    && s.ProcessingRunId == request.ProcessingRunId)
                .Select(s => new { s.CodeType, s.CodeValue })
                .ToListAsync(cancellationToken);

            var existingSet = existingKeys
                .Select(k => (k.CodeType, k.CodeValue))
                .ToHashSet();

            filteredInserts = toInsert
                .Where(s => !existingSet.Contains((s.CodeType, s.CodeValue)))
                .ToList();

            duplicatesSkipped = toInsert.Count - filteredInserts.Count;
        }

        // Phase 3: batch insert within a single transaction — no partial commits
        if (filteredInserts.Count > 0)
        {
            await dbContext.MedicalCodeSuggestions.AddRangeAsync(filteredInserts, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        stopwatch.Stop();

        var accepted = filteredInserts.Count;
        _logger.LogInformation(
            "Code suggestion ingestion completed. PatientId={PatientId}, SourceDocumentId={SourceDocumentId}, " +
            "Accepted={Accepted}, DuplicatesSkipped={DuplicatesSkipped}, SchemaDiscarded={SchemaDiscarded}, ElapsedMs={ElapsedMs}",
            patientId, request.SourceDocumentId, accepted, duplicatesSkipped, discarded.Count, stopwatch.ElapsedMilliseconds);

        var manualCodingRequired = accepted == 0;
        return new MedicalCodeSuggestionIngestionResult(
            PatientId: patientId,
            SourceDocumentId: request.SourceDocumentId,
            ProcessingRunId: request.ProcessingRunId,
            AcceptedCount: accepted,
            DuplicatesSkippedCount: duplicatesSkipped,
            SchemaInvalidDiscardedCount: discarded.Count,
            ManualCodingRequired: manualCodingRequired,
            ElapsedMs: stopwatch.ElapsedMilliseconds,
            Discarded: discarded);
    }
}
