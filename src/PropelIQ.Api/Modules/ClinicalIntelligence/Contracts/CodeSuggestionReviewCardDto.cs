namespace PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;

/// <summary>
/// Trust-first response contract for SCR-018 (Code Verification Panel).
/// Enforces citation-first rendering order: source reference and snippet evidence
/// are always populated before review action metadata is surfaced to the frontend.
/// AC-1, AC-2, AC-3 (us_043): action controls must not be shown until the
/// <see cref="Citation"/> section has fully loaded.
/// </summary>
public sealed record CodeSuggestionReviewCardDto
{
    /// <summary>Unique identifier for the code suggestion record.</summary>
    public required Guid SuggestionId { get; init; }

    /// <summary>Patient this suggestion belongs to.</summary>
    public required string PatientId { get; init; }

    // ─── Section 1: Code identity ────────────────────────────────────────────
    // Must be present at the top of each card per SCR-018 layout specification.

    /// <summary>Code type discriminator: "ICD10" or "CPT".</summary>
    public required string CodeType { get; init; }

    /// <summary>The medical code value (e.g. "J18.9").</summary>
    public required string CodeValue { get; init; }

    /// <summary>Human-readable description of the code.</summary>
    public required string CodeDescription { get; init; }

    /// <summary>AI model confidence score [0.00 – 1.00].</summary>
    public required decimal ConfidenceScore { get; init; }

    /// <summary>True when confidence is below the 0.70 low-confidence threshold.</summary>
    public required bool IsLowConfidence { get; init; }

    // ─── Section 2: Citation (trust-first evidence block) ────────────────────
    // Frontend MUST render this block before action controls are shown (UXR-103).

    public required CodeSuggestionCitationBlock Citation { get; init; }

    // ─── Section 3: Review action state ──────────────────────────────────────
    // Only surfaced after citation block is confirmed present by the frontend.

    public required CodeSuggestionReviewActionState ReviewAction { get; init; }

    // ─── Section 4: Processing / loading state ───────────────────────────────
    // Consumed by skeleton rendering logic (AC-4 / UXR-501).

    /// <summary>
    /// True when the AI pipeline is still generating suggestions for this patient
    /// and additional suggestions may appear. Frontend shows a loading skeleton
    /// when this flag is true (AC-4: skeleton within 200 ms of page render).
    /// </summary>
    public required bool SuggestionsLoadingInProgress { get; init; }

    /// <summary>UTC timestamp when this suggestion was generated.</summary>
    public required DateTime SuggestedAt { get; init; }

    /// <summary>Optional: the processing run that produced this suggestion.</summary>
    public string? ProcessingRunId { get; init; }
}

/// <summary>
/// Citation/evidence block for a code suggestion card.
/// Always populated — deleted-source and long-snippet edge cases are handled here.
/// Must be rendered ABOVE accept/reject controls (UXR-103).
/// </summary>
public sealed record CodeSuggestionCitationBlock
{
    /// <summary>
    /// The source document identifier.
    /// Null when the document has been deleted (see <see cref="IsSourceAvailable"/>).
    /// </summary>
    public Guid? SourceDocumentId { get; init; }

    /// <summary>
    /// Source filename as displayed in the citation header.
    /// Returns <c>"Source document no longer available"</c> when the document has been deleted.
    /// Never null — always provides a reviewable reference text.
    /// </summary>
    public required string SourceReference { get; init; }

    /// <summary>
    /// True when the source document record is still present in the system.
    /// False (with <see cref="SourceReference"/> = "Source document no longer available")
    /// when the document has been deleted; suggestion remains reviewable because
    /// the snippet is stored on the suggestion itself.
    /// </summary>
    public required bool IsSourceAvailable { get; init; }

    /// <summary>
    /// Extracted text snippet (truncated to 500 characters when longer).
    /// The stored snippet is always available even when the source document is deleted.
    /// </summary>
    public required string SnippetPreview { get; init; }

    /// <summary>
    /// True when the full extracted text snippet exceeds 500 characters and
    /// <see cref="SnippetPreview"/> is a truncated representation.
    /// Frontend renders a "Show more" expand control when true.
    /// </summary>
    public required bool SnippetHasMore { get; init; }

    /// <summary>
    /// Total character count of the full extracted text snippet.
    /// Used by frontend to build the expand control label (e.g. "Show 1 240 more characters").
    /// </summary>
    public required int FullSnippetLength { get; init; }

    /// <summary>
    /// Relative URL to retrieve the full, non-truncated snippet.
    /// Null when <see cref="SnippetHasMore"/> is false.
    /// Format: <c>/api/v1/patients/{patientId}/code-suggestions/{suggestionId}/snippet</c>
    /// </summary>
    public string? FullSnippetEndpoint { get; init; }
}

/// <summary>
/// Review action block for a code suggestion card.
/// Always reflects the persisted <c>StaffAction</c> state.
/// Frontend should render action controls only after the citation block is loaded.
/// </summary>
public sealed record CodeSuggestionReviewActionState
{
    /// <summary>Current action state: "Pending", "Accepted", "Rejected", "Substituted".</summary>
    public required string StaffAction { get; init; }

    /// <summary>True when the suggestion is still awaiting staff review.</summary>
    public required bool IsPending { get; init; }

    /// <summary>Substitute code chosen by staff. Null unless <see cref="StaffAction"/> is "Substituted".</summary>
    public string? StaffSubstituteCode { get; init; }

    /// <summary>Identity of the staff member who reviewed the suggestion. Null when still pending.</summary>
    public string? ReviewedBy { get; init; }

    /// <summary>UTC timestamp of the review decision. Null when still pending.</summary>
    public DateTime? ReviewedAt { get; init; }
}

/// <summary>
/// Response wrapper for the SCR-018 trust-first code review panel endpoint.
/// </summary>
public sealed record CodeSuggestionReviewPanelResponse
{
    public required string PatientId { get; init; }
    public required int TotalCount { get; init; }
    public required int PendingCount { get; init; }
    public required int LowConfidenceCount { get; init; }

    /// <summary>
    /// True when no code suggestions exist for the patient.
    /// Signals staff to code manually.
    /// </summary>
    public required bool ManualCodingRequired { get; init; }

    /// <summary>
    /// True when the AI pipeline is still generating suggestions.
    /// Frontend displays a loading skeleton while this is true.
    /// </summary>
    public required bool SuggestionsLoadingInProgress { get; init; }

    public required long ElapsedMs { get; init; }

    /// <summary>Review cards ordered citation-first per SCR-018 layout contract.</summary>
    public required IReadOnlyList<CodeSuggestionReviewCardDto> Cards { get; init; }
}
