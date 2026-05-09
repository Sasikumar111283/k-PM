using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

/// <summary>Snapshot of reviewed suggestion counts for a patient session.</summary>
public sealed record AgreementRateSnapshot(
    int AcceptedCount,
    int SubstitutedCount,
    int RejectedCount,
    int TotalReviewed,
    double? AgreementRatePercent,
    /// <summary>Number of suggestions still in Pending state for this patient.</summary>
    int PendingCount = 0,
    /// <summary>
    /// True when all suggestions have been reviewed (PendingCount == 0 and TotalSuggestions > 0).
    /// Agreement rate is only considered finalised when IsComplete is true (AC-1 / us_045).
    /// </summary>
    bool IsComplete = false);

public interface IAgreementRateService
{
    /// <summary>
    /// Computes the AI-Human agreement rate for a patient's coding session.
    ///
    /// Agreement rate = Accepted / (Accepted + Rejected + Substituted) × 100.
    /// Returns null when no reviewed suggestions exist (denominator is zero).
    /// Substituted outcomes are NOT counted as agreed (FR-042 / us_044).
    /// </summary>
    Task<double?> ComputeAsync(string patientId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the full per-action breakdown alongside the computed rate.
    /// Used by the stats sidebar in the code-verification page (FR-042).
    /// </summary>
    Task<AgreementRateSnapshot> GetSnapshotAsync(string patientId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Calculates the AI-Human agreement rate for staff code-review sessions (FR-042 / us_044).
///
/// The agreement rate measures how often Staff accepted AI suggestions without modification.
/// Substituted outcomes are treated as disagreements to surface AI accuracy gaps for Admin reporting.
/// Rejected outcomes are also disagreements.
///
/// Formula: AgreementRate = AcceptedCount / TotalReviewed × 100
/// where TotalReviewed = AcceptedCount + RejectedCount + SubstitutedCount.
/// </summary>
public sealed class AgreementRateService : IAgreementRateService
{
    private readonly IDbContextFactory<PropelIQDbContext> _contextFactory;
    private readonly ILogger<AgreementRateService> _logger;

    public AgreementRateService(
        IDbContextFactory<PropelIQDbContext> contextFactory,
        ILogger<AgreementRateService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<double?> ComputeAsync(string patientId, CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(patientId, cancellationToken);
        return snapshot.AgreementRatePercent;
    }

    public async Task<AgreementRateSnapshot> GetSnapshotAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        // Single aggregation query: count by action (including Pending) in one DB round-trip.
        var counts = await context.MedicalCodeSuggestions
            .AsNoTracking()
            .Where(s => s.PatientId == patientId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Accepted    = g.Count(s => s.StaffAction == StaffCodeAction.Accepted),
                Rejected    = g.Count(s => s.StaffAction == StaffCodeAction.Rejected),
                Substituted = g.Count(s => s.StaffAction == StaffCodeAction.Substituted),
                Pending     = g.Count(s => s.StaffAction == StaffCodeAction.Pending),
                Total       = g.Count(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (counts is null)
        {
            // No suggestions exist for this patient.
            return new AgreementRateSnapshot(0, 0, 0, 0, null, PendingCount: 0, IsComplete: false);
        }

        var reviewed = counts.Accepted + counts.Rejected + counts.Substituted;

        // In-progress guard (AC-1 / us_045): do not finalise rate while any Pending remain.
        // Edge case: session with zero reviewed suggestions stays In Progress.
        var isComplete = counts.Total > 0 && counts.Pending == 0;

        double? rate = reviewed > 0
            ? Math.Round((double)counts.Accepted / reviewed * 100.0, 1)
            : null;

        _logger.LogDebug(
            "Agreement rate for patient {PatientId}: Accepted={A}, Rejected={R}, Substituted={S}, Pending={P}, IsComplete={IsComplete}, Rate={Rate}",
            patientId, counts.Accepted, counts.Rejected, counts.Substituted, counts.Pending, isComplete, rate);

        return new AgreementRateSnapshot(
            AcceptedCount: counts.Accepted,
            SubstitutedCount: counts.Substituted,
            RejectedCount: counts.Rejected,
            TotalReviewed: reviewed,
            AgreementRatePercent: rate,
            PendingCount: counts.Pending,
            IsComplete: isComplete);
    }
}
