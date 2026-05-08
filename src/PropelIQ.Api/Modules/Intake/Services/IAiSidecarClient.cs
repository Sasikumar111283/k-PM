namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// Sidecar extraction result payload from the FastAPI conversational intake service.
/// Field names match the snake_case JSON returned by the Python sidecar.
/// </summary>
public sealed class SidecarExtractionResult
{
    public string Status { get; init; } = "ai_unavailable";
    public SidecarSuggestions? Suggestions { get; init; }
    public bool ManualFormCta { get; init; }
    public string? Message { get; init; }
    public int TokenUsage { get; init; }
    public bool ValidationPassed { get; init; }
}

public sealed class SidecarSuggestions
{
    public List<SidecarItem> Symptoms { get; init; } = [];
    public List<SidecarItem> Medications { get; init; } = [];
    public List<SidecarItem> Allergies { get; init; } = [];
    public List<SidecarItem> History { get; init; } = [];
}

public sealed class SidecarItem
{
    public string Value { get; init; } = string.Empty;
    public double Confidence { get; init; }
    public string? SourceExcerpt { get; init; }
}

/// <summary>
/// Client interface for the internal FastAPI AI sidecar service.
/// Enforces localhost-only constraint (AIR-S01).
/// </summary>
public interface IAiSidecarClient
{
    /// <summary>
    /// Sends patient messages to the sidecar for NLP extraction.
    /// Returns null when the sidecar is unreachable or the circuit breaker is open.
    /// Never throws — all errors are captured in the returned <see cref="SidecarExtractionResult"/>.
    /// </summary>
    Task<SidecarExtractionResult> ExtractAsync(
        string appointmentId,
        string conversationId,
        IReadOnlyList<string> patientMessages,
        CancellationToken cancellationToken = default);
}
