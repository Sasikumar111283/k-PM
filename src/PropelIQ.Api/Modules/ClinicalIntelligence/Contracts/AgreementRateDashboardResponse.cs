namespace PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;

// ─── Threshold classification (AC-4 / us_045) ────────────────────────────────

/// <summary>
/// Severity classification for aggregate agreement rate relative to the 98% target.
/// Used by SCR-023 to drive colour + text label rendering (UXR-205: never colour alone).
/// </summary>
public enum AgreementRateThreshold
{
    /// <summary>Aggregate rate ≥ 98%. Clinical quality target met.</summary>
    MeetsTarget = 0,

    /// <summary>Aggregate rate ≥ 94% and &lt; 98%. Amber warning — approaching threshold.</summary>
    BelowTargetAmber = 1,

    /// <summary>Aggregate rate &lt; 94%. Red alert — actionable quality regression.</summary>
    BelowTargetRed = 2,

    /// <summary>No reviewed suggestions yet — threshold cannot be evaluated.</summary>
    Unavailable = 3,
}

// ─── Per-provider/staff rate slice ───────────────────────────────────────────

/// <summary>Agreement rate breakdown for a single reviewing staff member.</summary>
public sealed record ProviderAgreementRate(
    string StaffUserId,
    int AcceptedCount,
    int RejectedCount,
    int SubstitutedCount,
    int TotalReviewed,
    double? AgreementRatePercent);

// ─── Per-patient session summary ─────────────────────────────────────────────

/// <summary>
/// Session-level summary for a single patient's coding review.
/// A session is <em>complete</em> when no <c>Pending</c> suggestions remain.
/// (AC-2 / us_045 edge case: zero-reviewed sessions stay In Progress.)
/// </summary>
public sealed record PatientSessionSummary(
    string PatientId,
    int TotalSuggestions,
    int AcceptedCount,
    int RejectedCount,
    int SubstitutedCount,
    int PendingCount,
    bool IsComplete,
    /// <summary>Null when session is not yet complete (IsComplete = false).</summary>
    double? FinalAgreementRatePercent,
    DateTime? LastReviewedAt);

// ─── Recent rejected-code slice ───────────────────────────────────────────────

/// <summary>A single recently rejected code, used for model-improvement review (AC-3 / us_045).</summary>
public sealed record RecentlyRejectedCode(
    Guid SuggestionId,
    string PatientId,
    string CodeType,
    string CodeValue,
    string CodeDescription,
    decimal ConfidenceScore,
    string? RejectReason,
    string? RejectedBy,
    DateTime? RejectedAt);

// ─── Action breakdown ─────────────────────────────────────────────────────────

/// <summary>Global counts for Accept / Reject / Substitute across all sessions.</summary>
public sealed record ActionBreakdown(
    int AcceptedCount,
    int RejectedCount,
    int SubstitutedCount,
    int PendingCount,
    int TotalSuggestions);

// ─── Top-level admin dashboard response (SCR-023) ────────────────────────────

/// <summary>
/// Admin agreement-rate dashboard response for SCR-023 (AC-3, AC-4 / us_045).
/// Includes overall rate, provider breakdown, action counts, session summaries,
/// and recently rejected codes for model-improvement review.
/// </summary>
public sealed record AgreementRateDashboardResponse(
    /// <summary>Aggregate rate: Accepted / all reviewed × 100 across all sessions. Null when nothing reviewed yet.</summary>
    double? OverallAgreementRatePercent,

    /// <summary>Threshold classification relative to 98% target (AC-4).</summary>
    AgreementRateThreshold ThresholdStatus,

    /// <summary>Human-readable threshold status label (AC-4: colour + text — never colour alone).</summary>
    string ThresholdLabel,

    ActionBreakdown ActionBreakdown,

    /// <summary>Per-reviewer agreement rates, sorted descending by total reviewed.</summary>
    IReadOnlyList<ProviderAgreementRate> ByProvider,

    /// <summary>Per-patient session summaries, most recently reviewed first.</summary>
    IReadOnlyList<PatientSessionSummary> Sessions,

    /// <summary>Recently rejected codes for model-improvement review table (AC-3).</summary>
    IReadOnlyList<RecentlyRejectedCode> RecentlyRejected,

    /// <summary>Total number of sessions returned (may be capped by query limit).</summary>
    int TotalSessionCount,

    /// <summary>UTC timestamp of when this snapshot was computed.</summary>
    DateTime ComputedAtUtc
);
