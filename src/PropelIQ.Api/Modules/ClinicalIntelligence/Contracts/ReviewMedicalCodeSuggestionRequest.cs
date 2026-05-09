namespace PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;

/// <summary>
/// Request payload for the PATCH review-action endpoint (us_044 / AC-1, AC-2, AC-3).
/// Supports Accept, Reject (with optional reason), and Substitute (with required substitute code).
/// </summary>
public sealed record ReviewMedicalCodeSuggestionRequest(
    /// <summary>
    /// Target review action: "Accepted", "Rejected", or "Substituted".
    /// Case-insensitive during validation.
    /// </summary>
    string Action,

    /// <summary>
    /// Substitute code entered by Staff. Required when <see cref="Action"/> is "Substituted".
    /// Accepted as free text in Phase 1 — no online ICD-10/CPT format validation gate.
    /// </summary>
    string? SubstituteCode = null,

    /// <summary>
    /// Optional reject reason for documentation. Accepted only when <see cref="Action"/> is "Rejected".
    /// Stored verbatim; not surfaced to the patient.
    /// </summary>
    string? RejectReason = null
);

/// <summary>
/// Outcome of a review-action mutation (us_044).
/// </summary>
public sealed record CodeSuggestionReviewResult(
    /// <summary>True when the suggestion was already in the requested action state and no DB write occurred.</summary>
    bool IsNoOp,

    Guid SuggestionId,

    /// <summary>Final <c>StaffAction</c> value stored on the suggestion after the operation.</summary>
    string FinalAction,

    /// <summary>
    /// Updated AI-Human agreement rate for the patient session, expressed as a percentage [0–100].
    /// Null when the patient has no reviewed suggestions yet.
    /// </summary>
    double? AgreementRatePercent
);
