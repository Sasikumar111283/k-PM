using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Request body for staging AI extraction candidates into a patient review session.
/// Sent by the backend after receiving extraction results from the AI sidecar.
/// </summary>
public sealed class StageIntakeRequest
{
    public List<IntakeCandidateItem> Symptoms { get; init; } = [];
    public List<IntakeCandidateItem> Medications { get; init; } = [];
    public List<IntakeCandidateItem> Allergies { get; init; } = [];
    public List<IntakeCandidateItem> History { get; init; } = [];
}

/// <summary>
/// A single AI-extracted candidate item from the conversational intake sidecar.
/// </summary>
public sealed class IntakeCandidateItem
{
    [Required]
    [MaxLength(500)]
    public string Value { get; init; } = string.Empty;

    [Range(0.0, 1.0)]
    public double Confidence { get; init; }

    [MaxLength(1000)]
    public string? SourceExcerpt { get; init; }
}
