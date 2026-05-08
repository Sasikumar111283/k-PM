using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Request body for manual intake form submission.
/// Allows patient to directly enter medical information without AI processing.
/// All fields except Vitals are required for AC-1 compliance.
/// </summary>
public sealed class ManualIntakeRequest
{
    [Required(ErrorMessage = "Medical history is required.")]
    [MinLength(5, ErrorMessage = "Medical history must be at least 5 characters.")]
    [MaxLength(2000, ErrorMessage = "Medical history cannot exceed 2000 characters.")]
    public string MedicalHistory { get; init; } = string.Empty;

    [Required(ErrorMessage = "Current medications are required.")]
    [MinLength(5, ErrorMessage = "Medications must be at least 5 characters.")]
    [MaxLength(2000, ErrorMessage = "Medications cannot exceed 2000 characters.")]
    public string Medications { get; init; } = string.Empty;

    [Required(ErrorMessage = "Allergies are required.")]
    [MinLength(5, ErrorMessage = "Allergies must be at least 5 characters.")]
    [MaxLength(2000, ErrorMessage = "Allergies cannot exceed 2000 characters.")]
    public string Allergies { get; init; } = string.Empty;

    [Required(ErrorMessage = "Current symptoms are required.")]
    [MinLength(5, ErrorMessage = "Symptoms must be at least 5 characters.")]
    [MaxLength(2000, ErrorMessage = "Symptoms cannot exceed 2000 characters.")]
    public string Symptoms { get; init; } = string.Empty;

    /// <summary>
    /// Optional vital measurements as free-form text.
    /// Examples: "BP 120/80, Temp 98.6F", "Heart rate 72"
    /// </summary>
    [MaxLength(500, ErrorMessage = "Vitals cannot exceed 500 characters.")]
    public string? Vitals { get; init; }
}

/// <summary>
/// Response from manual intake submission or load.
/// Returns created or updated IntakeRecord with source and confirmation status.
/// </summary>
public sealed class ManualIntakeResponse
{
    /// <summary>Unique identifier for the created or updated IntakeRecord.</summary>
    public Guid IntakeId { get; init; }

    /// <summary>Always "Manual" for manual intake submissions.</summary>
    public string Source { get; init; } = "Manual";

    /// <summary>Always true for manual intake (AC-2: manual submit immediately confirms).</summary>
    public bool IsConfirmedByPatient { get; init; } = true;

    /// <summary>ISO 8601 timestamp when the intake was first submitted.</summary>
    public DateTime SubmittedAt { get; init; }

    /// <summary>ISO 8601 timestamp when the intake was last edited. On first submission, equals SubmittedAt.</summary>
    public DateTime LastEditedAt { get; init; }

    /// <summary>
    /// When true, indicates the API loaded an existing intake record in edit mode.
    /// The frontend should treat this as an update operation, not a new record creation.
    /// </summary>
    public bool IsEditMode { get; init; }
}

/// <summary>
/// Edit-mode load response carrying the existing intake data so the frontend can pre-populate the form.
/// </summary>
public sealed class ManualIntakeLoadResponse
{
    /// <summary>Unique identifier for the existing IntakeRecord.</summary>
    public Guid IntakeId { get; init; }

    /// <summary>The existing medical history text.</summary>
    public string? MedicalHistory { get; init; }

    /// <summary>The existing medications text.</summary>
    public string? Medications { get; init; }

    /// <summary>The existing allergies text.</summary>
    public string? Allergies { get; init; }

    /// <summary>The existing symptoms text.</summary>
    public string? Symptoms { get; init; }

    /// <summary>The existing vitals text.</summary>
    public string? Vitals { get; init; }

    /// <summary>ISO 8601 timestamp when the intake was last edited.</summary>
    public DateTime LastEditedAt { get; init; }

    /// <summary>ISO 8601 timestamp when the intake was first submitted.</summary>
    public DateTime SubmittedAt { get; init; }

    /// <summary>Always true in edit-mode load (manual intake is immediately confirmed).</summary>
    public bool IsConfirmedByPatient { get; init; } = true;
}

/// <summary>
/// Validation error response when manual intake submission fails validation.
/// Preserves valid field values so the frontend can re-populate the form.
/// </summary>
public sealed class ManualIntakeValidationError
{
    /// <summary>Validation error code (e.g., "REQUIRED_FIELD", "FIELD_TOO_LONG").</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Human-readable error message for display to the patient.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Field name that failed validation (e.g., "MedicalHistory", "Medications").</summary>
    public string Field { get; init; } = string.Empty;
}
