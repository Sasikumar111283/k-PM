using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

/// <summary>
/// Outcome codes returned by the review service to allow structured controller responses.
/// </summary>
public enum ReviewOutcomeCode
{
    Success,
    SuggestionNotFound,
    PatientMismatch,
    AlreadyReviewed
}

/// <summary>
/// Internal carrier combining the outcome code and the final result payload.
/// Used to distinguish not-found / already-reviewed paths from data mapping.
/// </summary>
public sealed record ReviewServiceOutcome(
    ReviewOutcomeCode Code,
    CodeSuggestionReviewResult? Result = null);

public interface IMedicalCodeSuggestionReviewService
{
    /// <summary>
    /// Apply an Accept, Reject, or Substitute action to a pending suggestion.
    /// Enforces idempotent accept: if the suggestion is already <c>Accepted</c>, returns a no-op result.
    /// Writes an immutable AuditLog UPDATE entry on each non-no-op transition.
    /// </summary>
    Task<ReviewServiceOutcome> ReviewAsync(
        string patientId,
        Guid suggestionId,
        StaffCodeAction action,
        string? substituteCode,
        string? rejectReason,
        string actorUserId,
        string actorRole,
        string sourceIp,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Orchestrates the accept / reject / substitute state machine for <see cref="MedicalCodeSuggestion"/>.
///
/// Transition rules (us_044):
/// - <c>Accepted</c>:    Sets StaffAction, ReviewedBy, ReviewedAt. Idempotent if already Accepted (no-op).
/// - <c>Rejected</c>:    Sets StaffAction, ReviewedBy, ReviewedAt, optional RejectReason. No verified write.
/// - <c>Substituted</c>: Sets StaffAction, ReviewedBy, ReviewedAt, StaffSubstituteCode.
///                       Original AI suggestion values are preserved for agreement analysis.
///
/// Audit: immutable UPDATE entry via <see cref="IAuditService"/> written after commit (separate DB context).
/// Agreement rate: queried via <see cref="IAgreementRateService"/> after each non-no-op transition.
/// </summary>
public sealed class MedicalCodeSuggestionReviewService : IMedicalCodeSuggestionReviewService
{
    private readonly IDbContextFactory<PropelIQDbContext> _contextFactory;
    private readonly IAuditService _auditService;
    private readonly IAgreementRateService _agreementRateService;
    private readonly ILogger<MedicalCodeSuggestionReviewService> _logger;

    public MedicalCodeSuggestionReviewService(
        IDbContextFactory<PropelIQDbContext> contextFactory,
        IAuditService auditService,
        IAgreementRateService agreementRateService,
        ILogger<MedicalCodeSuggestionReviewService> logger)
    {
        _contextFactory = contextFactory;
        _auditService = auditService;
        _agreementRateService = agreementRateService;
        _logger = logger;
    }

    public async Task<ReviewServiceOutcome> ReviewAsync(
        string patientId,
        Guid suggestionId,
        StaffCodeAction action,
        string? substituteCode,
        string? rejectReason,
        string actorUserId,
        string actorRole,
        string sourceIp,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        MedicalCodeSuggestion? suggestion;
        try
        {
            suggestion = await context.MedicalCodeSuggestions
                .FirstOrDefaultAsync(
                    s => s.SuggestionId == suggestionId,
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load suggestion {SuggestionId} for review.", suggestionId);
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        if (suggestion is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new ReviewServiceOutcome(ReviewOutcomeCode.SuggestionNotFound);
        }

        // Ensure the suggestion belongs to the requested patient (route authorization).
        if (!string.Equals(suggestion.PatientId, patientId, StringComparison.Ordinal))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new ReviewServiceOutcome(ReviewOutcomeCode.PatientMismatch);
        }

        // Idempotent accept guard (AC-1 / us_044 edge case):
        // If already Accepted, return a no-op result without touching DB or emitting an audit event.
        if (action == StaffCodeAction.Accepted && suggestion.StaffAction == StaffCodeAction.Accepted)
        {
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogDebug(
                "Accept on already-accepted suggestion {SuggestionId} for patient {PatientId}. Returning no-op.",
                suggestionId, patientId);

            var noOpRate = await _agreementRateService.ComputeAsync(patientId, cancellationToken);

            return new ReviewServiceOutcome(
                ReviewOutcomeCode.AlreadyReviewed,
                new CodeSuggestionReviewResult(
                    IsNoOp: true,
                    SuggestionId: suggestionId,
                    FinalAction: suggestion.StaffAction.ToString(),
                    AgreementRatePercent: noOpRate));
        }

        // Apply state transition.
        var now = DateTime.UtcNow;
        suggestion.StaffAction = action;
        suggestion.ReviewedBy = actorUserId;
        suggestion.ReviewedAt = now;

        switch (action)
        {
            case StaffCodeAction.Substituted:
                // Store substitute; original CodeValue/CodeDescription retained for agreement analysis.
                suggestion.StaffSubstituteCode = substituteCode;
                break;

            case StaffCodeAction.Rejected:
                suggestion.RejectReason = rejectReason;
                break;

            case StaffCodeAction.Accepted:
                // No extra fields beyond the shared ReviewedBy/ReviewedAt stamp.
                break;
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(
                ex,
                "Review transaction failed for suggestion {SuggestionId} action {Action}.",
                suggestionId, action);
            throw;
        }

        // AC-4: Immutable audit entry written after commit via independent DB context (retry-safe).
        await WriteAuditAsync(
            actorUserId,
            actorRole,
            sourceIp,
            suggestionId,
            action,
            cancellationToken);

        var agreementRate = await _agreementRateService.ComputeAsync(patientId, cancellationToken);

        _logger.LogInformation(
            "Review action {Action} applied to suggestion {SuggestionId} for patient {PatientId} by {Actor}. AgreementRate={Rate}",
            action, suggestionId, patientId, actorUserId, agreementRate);

        return new ReviewServiceOutcome(
            ReviewOutcomeCode.Success,
            new CodeSuggestionReviewResult(
                IsNoOp: false,
                SuggestionId: suggestionId,
                FinalAction: action.ToString(),
                AgreementRatePercent: agreementRate));
    }

    private async Task WriteAuditAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid suggestionId,
        StaffCodeAction action,
        CancellationToken cancellationToken)
    {
        var context = JsonSerializer.Serialize(new
        {
            entity = nameof(MedicalCodeSuggestion),
            entityId = suggestionId.ToString(),
            staffAction = action.ToString()
        });

        try
        {
            await _auditService.LogAsync(
                new AuditLogRequest(
                    ActorUserId: actorUserId,
                    ActorRole: actorRole,
                    Action: AuditAction.Update,
                    EntityType: nameof(MedicalCodeSuggestion),
                    EntityId: suggestionId.ToString(),
                    SourceIPAddress: sourceIp,
                    AdditionalContext: context),
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Audit failure must not surface to the caller after a successful commit.
            // Log the failure and continue (AC-4 has retry logic inside AuditService).
            _logger.LogError(
                ex,
                "Audit log write failed for review action {Action} on suggestion {SuggestionId}.",
                action, suggestionId);
        }
    }
}
