using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Request body for applying patient accept/correct/reject decisions to staged intake items.
/// </summary>
public sealed class ConfirmItemsRequest
{
    [Required]
    [MinLength(1)]
    public List<IntakeItemDecision> Decisions { get; init; } = [];
}

/// <summary>
/// A single patient decision on one AI-extracted intake item.
/// </summary>
public sealed class IntakeItemDecision
{
    /// <summary>Matches <see cref="ConfirmedIntakeItemDto.ItemKey"/> (e.g., "symptom_0").</summary>
    [Required]
    public string ItemKey { get; init; } = string.Empty;

    /// <summary>
    /// Category the item belongs to: "symptoms" | "medications" | "allergies" | "history".
    /// </summary>
    [Required]
    public string Category { get; init; } = string.Empty;

    /// <summary>True when the patient accepts or corrects this item; false to reject it.</summary>
    public bool IsAccepted { get; init; }

    /// <summary>
    /// Optional patient-supplied replacement value. Only applied when <see cref="IsAccepted"/> is true.
    /// Null means the patient accepts the original AI-extracted value as-is.
    /// </summary>
    [MaxLength(500)]
    public string? CorrectedValue { get; init; }
}
