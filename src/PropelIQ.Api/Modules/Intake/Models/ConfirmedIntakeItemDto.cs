namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Represents a single AI-extracted intake item that has been presented to the patient for review.
/// Tracks the original AI suggestion alongside any patient correction or acceptance decision.
/// </summary>
public sealed class ConfirmedIntakeItemDto
{
    /// <summary>Unique key within the session (e.g., "symptom_0", "medication_1").</summary>
    public string ItemKey { get; init; } = string.Empty;

    /// <summary>Original value extracted by the AI sidecar.</summary>
    public string OriginalValue { get; init; } = string.Empty;

    /// <summary>
    /// Patient-supplied correction. Null when the patient accepts the original value as-is.
    /// Only populated when <see cref="IsAccepted"/> is true.
    /// </summary>
    public string? CorrectedValue { get; set; }

    /// <summary>
    /// True when the patient explicitly accepts or corrects this item.
    /// False (default) means the item has not been reviewed yet or was rejected.
    /// Rejected items (IsAccepted = false at submit time) are never persisted (AC-3).
    /// </summary>
    public bool IsAccepted { get; set; }

    /// <summary>AI confidence score (0.0–1.0) for the extracted value.</summary>
    public double Confidence { get; init; }

    /// <summary>Source excerpt from the patient conversation used to derive this item.</summary>
    public string? SourceExcerpt { get; init; }
}
