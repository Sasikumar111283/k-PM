using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Queries;

/// <summary>
/// Query parameters for the agreement-rate admin dashboard.
/// All filters are optional; omitting them returns a global snapshot.
/// </summary>
public sealed record GetAgreementRateDashboardQuery(
    /// <summary>Maximum number of recently-rejected codes to return (default 25).</summary>
    int RecentRejectionLimit = 25,

    /// <summary>Maximum number of patient sessions to include in the session list (default 100).</summary>
    int SessionLimit = 100,

    /// <summary>If set, restricts the query to reviews performed by this staff user.</summary>
    string? StaffUserIdFilter = null,

    /// <summary>If set, restricts to sessions reviewed on or after this UTC date.</summary>
    DateTime? FromUtc = null,

    /// <summary>If set, restricts to sessions reviewed on or before this UTC date.</summary>
    DateTime? ToUtc = null
);

/// <summary>
/// Executes the agreement-rate dashboard data projection directly against the database.
///
/// All projections are computed from <see cref="MedicalCodeSuggestion"/> in a small number
/// of aggregation queries. No separate session entity is required — a "session" is
/// the aggregate of all suggestions for a given PatientId.
///
/// Session completeness: a session is complete when PendingCount == 0 and TotalSuggestions > 0.
/// Agreement rate is only finalised for complete sessions (AC-1 edge case: zero-reviewed stays In Progress).
/// </summary>
public sealed class GetAgreementRateDashboardQueryHandler
{
    private const double MeetsTargetThreshold = 98.0;
    private const double AmberThreshold = 94.0;

    private readonly IDbContextFactory<PropelIQDbContext> _contextFactory;
    private readonly ILogger<GetAgreementRateDashboardQueryHandler> _logger;

    public GetAgreementRateDashboardQueryHandler(
        IDbContextFactory<PropelIQDbContext> contextFactory,
        ILogger<GetAgreementRateDashboardQueryHandler> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task<AgreementRateDashboardResponse> ExecuteAsync(
        GetAgreementRateDashboardQuery query,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var computedAt = DateTime.UtcNow;

        // ── 1. Global action breakdown ─────────────────────────────────────
        var globalCounts = await context.MedicalCodeSuggestions
            .AsNoTracking()
            .ApplyTimeFilter(query.FromUtc, query.ToUtc)
            .ApplyStaffFilter(query.StaffUserIdFilter)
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

        var breakdown = globalCounts is null
            ? new ActionBreakdown(0, 0, 0, 0, 0)
            : new ActionBreakdown(
                globalCounts.Accepted,
                globalCounts.Rejected,
                globalCounts.Substituted,
                globalCounts.Pending,
                globalCounts.Total);

        // ── 2. Overall agreement rate ──────────────────────────────────────
        var totalReviewed = breakdown.AcceptedCount + breakdown.RejectedCount + breakdown.SubstitutedCount;
        double? overallRate = totalReviewed > 0
            ? Math.Round((double)breakdown.AcceptedCount / totalReviewed * 100.0, 2)
            : null;

        // ── 3. Per-provider breakdown ──────────────────────────────────────
        var byProviderRaw = await context.MedicalCodeSuggestions
            .AsNoTracking()
            .ApplyTimeFilter(query.FromUtc, query.ToUtc)
            .Where(s => s.StaffAction != StaffCodeAction.Pending && s.ReviewedBy != null)
            .GroupBy(s => s.ReviewedBy!)
            .Select(g => new
            {
                StaffUserId = g.Key,
                Accepted    = g.Count(s => s.StaffAction == StaffCodeAction.Accepted),
                Rejected    = g.Count(s => s.StaffAction == StaffCodeAction.Rejected),
                Substituted = g.Count(s => s.StaffAction == StaffCodeAction.Substituted),
                Total       = g.Count(),
            })
            .OrderByDescending(g => g.Total)
            .ToListAsync(cancellationToken);

        var byProvider = byProviderRaw.Select(p => new ProviderAgreementRate(
            StaffUserId: p.StaffUserId,
            AcceptedCount: p.Accepted,
            RejectedCount: p.Rejected,
            SubstitutedCount: p.Substituted,
            TotalReviewed: p.Total,
            AgreementRatePercent: p.Total > 0
                ? Math.Round((double)p.Accepted / p.Total * 100.0, 2)
                : null
        )).ToList();

        // ── 4. Per-patient session summaries ──────────────────────────────
        var sessionRaw = await context.MedicalCodeSuggestions
            .AsNoTracking()
            .ApplyTimeFilter(query.FromUtc, query.ToUtc)
            .ApplyStaffFilter(query.StaffUserIdFilter)
            .GroupBy(s => s.PatientId)
            .Select(g => new
            {
                PatientId   = g.Key,
                Total       = g.Count(),
                Accepted    = g.Count(s => s.StaffAction == StaffCodeAction.Accepted),
                Rejected    = g.Count(s => s.StaffAction == StaffCodeAction.Rejected),
                Substituted = g.Count(s => s.StaffAction == StaffCodeAction.Substituted),
                Pending     = g.Count(s => s.StaffAction == StaffCodeAction.Pending),
                LastReviewed = g.Max(s => s.ReviewedAt),
            })
            .OrderByDescending(g => g.LastReviewed)
            .Take(query.SessionLimit)
            .ToListAsync(cancellationToken);

        var sessions = sessionRaw.Select(s =>
        {
            var reviewed = s.Accepted + s.Rejected + s.Substituted;
            // Session is complete when TotalSuggestions > 0 and no Pending remain.
            // Edge case (us_045): zero-reviewed sessions are never finalized.
            var isComplete = s.Total > 0 && s.Pending == 0;
            double? sessionRate = isComplete && reviewed > 0
                ? Math.Round((double)s.Accepted / reviewed * 100.0, 2)
                : null;

            return new PatientSessionSummary(
                PatientId: s.PatientId,
                TotalSuggestions: s.Total,
                AcceptedCount: s.Accepted,
                RejectedCount: s.Rejected,
                SubstitutedCount: s.Substituted,
                PendingCount: s.Pending,
                IsComplete: isComplete,
                FinalAgreementRatePercent: sessionRate,
                LastReviewedAt: s.LastReviewed);
        }).ToList();

        // ── 5. Recent rejections ───────────────────────────────────────────
        var recentRejectedRaw = await context.MedicalCodeSuggestions
            .AsNoTracking()
            .Where(s => s.StaffAction == StaffCodeAction.Rejected)
            .ApplyTimeFilter(query.FromUtc, query.ToUtc)
            .ApplyStaffFilter(query.StaffUserIdFilter)
            .OrderByDescending(s => s.ReviewedAt)
            .Take(query.RecentRejectionLimit)
            .Select(s => new
            {
                s.SuggestionId,
                s.PatientId,
                CodeType = s.CodeType.ToString(),
                s.CodeValue,
                s.CodeDescription,
                s.ConfidenceScore,
                s.RejectReason,
                s.ReviewedBy,
                s.ReviewedAt,
            })
            .ToListAsync(cancellationToken);

        var recentlyRejected = recentRejectedRaw.Select(r => new RecentlyRejectedCode(
            SuggestionId: r.SuggestionId,
            PatientId: r.PatientId,
            CodeType: r.CodeType,
            CodeValue: r.CodeValue,
            CodeDescription: r.CodeDescription,
            ConfidenceScore: r.ConfidenceScore,
            RejectReason: r.RejectReason,
            RejectedBy: r.ReviewedBy,
            RejectedAt: r.ReviewedAt
        )).ToList();

        // ── 6. Threshold classification ────────────────────────────────────
        var (thresholdStatus, thresholdLabel) = ClassifyThreshold(overallRate);

        var totalSessionCount = await context.MedicalCodeSuggestions
            .AsNoTracking()
            .ApplyTimeFilter(query.FromUtc, query.ToUtc)
            .ApplyStaffFilter(query.StaffUserIdFilter)
            .Select(s => s.PatientId)
            .Distinct()
            .CountAsync(cancellationToken);

        _logger.LogDebug(
            "Agreement rate dashboard computed. OverallRate={Rate} Threshold={Threshold} Sessions={Sessions}",
            overallRate, thresholdStatus, totalSessionCount);

        return new AgreementRateDashboardResponse(
            OverallAgreementRatePercent: overallRate,
            ThresholdStatus: thresholdStatus,
            ThresholdLabel: thresholdLabel,
            ActionBreakdown: breakdown,
            ByProvider: byProvider,
            Sessions: sessions,
            RecentlyRejected: recentlyRejected,
            TotalSessionCount: totalSessionCount,
            ComputedAtUtc: computedAt);
    }

    private static (AgreementRateThreshold Status, string Label) ClassifyThreshold(double? rate)
    {
        if (rate is null)
        {
            return (AgreementRateThreshold.Unavailable, "No reviewed sessions yet");
        }

        if (rate >= MeetsTargetThreshold)
        {
            return (AgreementRateThreshold.MeetsTarget, $"On target — {rate:F1}% agreement (target ≥ 98%)");
        }

        if (rate >= AmberThreshold)
        {
            return (AgreementRateThreshold.BelowTargetAmber, $"Below target — {rate:F1}% agreement (target ≥ 98%)");
        }

        return (AgreementRateThreshold.BelowTargetRed, $"Critical — {rate:F1}% agreement (target ≥ 98%)");
    }
}

// ─── IQueryable extension helpers ─────────────────────────────────────────────

file static class MedicalCodeSuggestionQueryExtensions
{
    internal static IQueryable<PropelIQ.Api.Modules.ClinicalIntelligence.Entities.MedicalCodeSuggestion>
        ApplyTimeFilter(
            this IQueryable<PropelIQ.Api.Modules.ClinicalIntelligence.Entities.MedicalCodeSuggestion> query,
            DateTime? fromUtc,
            DateTime? toUtc)
    {
        if (fromUtc.HasValue)
        {
            query = query.Where(s => s.ReviewedAt >= fromUtc.Value || s.SuggestedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(s => s.ReviewedAt <= toUtc.Value || s.SuggestedAt <= toUtc.Value);
        }

        return query;
    }

    internal static IQueryable<PropelIQ.Api.Modules.ClinicalIntelligence.Entities.MedicalCodeSuggestion>
        ApplyStaffFilter(
            this IQueryable<PropelIQ.Api.Modules.ClinicalIntelligence.Entities.MedicalCodeSuggestion> query,
            string? staffUserId)
    {
        return string.IsNullOrWhiteSpace(staffUserId)
            ? query
            : query.Where(s => s.ReviewedBy == staffUserId);
    }
}
