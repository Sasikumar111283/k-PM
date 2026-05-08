namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Request DTO for loading an existing submitted intake record in edit mode.
/// Contains appointment ID from route and no body parameters.
/// </summary>
public record IntakeEditLoadRequest;

/// <summary>
/// Response DTO for loading an existing submitted intake record in edit mode.
/// Contains all mutable fields and metadata for display in the edit UI.
/// If no IntakeRecord exists, returns default values so the UI can prompt "Start Intake".
/// </summary>
public record IntakeEditLoadResponse
{
    public Guid? IntakeId { get; set; }
    public bool HasExistingRecord { get; set; }
    public string? Vitals { get; set; }
    public string? MedicalHistory { get; set; }
    public string? Medications { get; set; }
    public string? Allergies { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? LastEditedAt { get; set; }
    public string? Source { get; set; }
}

/// <summary>
/// Request DTO for updating an existing submitted intake record.
/// Patient can edit any mutable field; Source and IsConfirmedByPatient remain unchanged.
/// Validation errors are returned as inline field-level errors without blocking the form.
/// </summary>
public record IntakeEditRequest
{
    public string? Vitals { get; set; }
    public string? MedicalHistory { get; set; }
    public string? Medications { get; set; }
    public string? Allergies { get; set; }
}

/// <summary>
/// Response DTO for a successful intake edit update.
/// Confirms the update was persisted and returns updated timestamps.
/// </summary>
public record IntakeEditResponse
{
    public Guid IntakeId { get; set; }
    public DateTime LastEditedAt { get; set; }
    public string Message { get; set; } = "Intake updated successfully";
}

/// <summary>
/// Validation error DTO for inline field-level validation feedback.
/// Allows the UI to display errors without blocking form submission.
/// </summary>
public record IntakeEditValidationError
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Error response DTO for intake edit failures.
/// Returns error code, message, and optional validation errors for inline display.
/// </summary>
public record IntakeEditErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public List<IntakeEditValidationError>? ValidationErrors { get; set; }
}
