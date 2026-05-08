namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Response returned to the frontend after an AI extraction attempt.
/// <para>
/// When <see cref="Status"/> is <c>ok</c> the <see cref="Session"/> is populated
/// and the frontend should render confirmation cards.
/// All other statuses indicate fallback paths.
/// </para>
/// </summary>
public sealed class ExtractConversationResponse
{
    /// <summary>
    /// Extraction outcome:
    /// <c>ok</c> — extraction succeeded; confirmation cards should render.
    /// <c>needs_rephrase</c> — input was ambiguous; ask patient to rephrase.
    /// <c>manual_fallback</c> — AI could not extract safely; switch to manual form.
    /// <c>ai_unavailable</c> — circuit breaker open; show friendly unavailability message.
    /// <c>timeout</c> — sidecar did not respond within SLO; no indefinite spinner shown (AC-5).
    /// </summary>
    public string Status { get; init; } = "ok";

    /// <summary>Friendly AI message to display as the next chat bubble.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>True when the frontend should show a prominent "Switch to Manual Form" CTA.</summary>
    public bool ShowManualFormCta { get; init; }

    /// <summary>
    /// Staged session containing extracted candidates.
    /// Only populated when <see cref="Status"/> is <c>ok</c>.
    /// </summary>
    public ConversationalIntakeSessionDto? Session { get; init; }
}
