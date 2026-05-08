namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Metadata about AI intake availability and the currently active intake mode.
/// Returned by the load endpoint so the frontend can automatically activate manual mode
/// when AI is unavailable (AC-4).
/// </summary>
public sealed class ManualIntakeAvailabilityDto
{
    /// <summary>
    /// True when the AI sidecar is currently available and healthy.
    /// False when AI is unavailable, timed out, or errored.
    /// Frontend uses this to decide between showing conversational intake vs. manual intake.
    /// </summary>
    public bool IsAiAvailable { get; init; }

    /// <summary>
    /// Active intake mode for this appointment.
    /// Values: "conversational" (AI intake is the default), "manual" (AI unavailable or patient switched).
    /// Frontend routes to the appropriate page based on this value.
    /// </summary>
    public string ActiveMode { get; init; } = "conversational";

    /// <summary>
    /// Optional user-friendly message explaining why AI mode is unavailable.
    /// Example: "AI assistant is temporarily unavailable. Please use the manual form."
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Fallback CTA text for manual mode activation.
    /// Default: "Use Manual Form"
    /// </summary>
    public string FallbackCta { get; init; } = "Use Manual Form";
}
