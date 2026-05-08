namespace PropelIQ.Api.Modules.Intake.Services;

using PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Service for manual intake form submission, load, and edit-mode handling.
/// Manages create-or-update semantics per appointment to prevent duplicate IntakeRecords.
/// Ensures manual intake remains fully operable independently of AI pipeline availability (AC-4).
/// </summary>
public interface IManualIntakeService
{
    /// <summary>
    /// Load existing intake record for edit mode or initialize empty state if none exists.
    /// Returns ManualIntakeLoadResponse with existing data (if present) and AI availability metadata.
    /// </summary>
    Task<(ManualIntakeLoadResponse? LoadResponse, ManualIntakeAvailabilityDto Availability)> LoadIntakeAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Submit manual intake form data.
    /// Creates a new IntakeRecord with Source=Manual and IsConfirmedByPatient=true,
    /// or updates an existing record if one already exists (edit mode).
    /// Never invokes AI processing. Returns ManualIntakeResponse with confirmation details.
    /// Throws ValidationException on field validation failure.
    /// </summary>
    Task<ManualIntakeResponse> SubmitIntakeAsync(
        Guid appointmentId,
        string patientId,
        ManualIntakeRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get AI availability status for the appointment.
    /// Used by frontend to decide between conversational and manual intake modes.
    /// </summary>
    Task<ManualIntakeAvailabilityDto> GetAvailabilityAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports manual draft values into canonical transition snapshot format.
    /// Does not write an IntakeRecord.
    /// </summary>
    Task<IntakeModeSnapshotDto> ExportManualSnapshotAsync(
        Guid appointmentId,
        string patientId,
        ManualCarryoverRequest request,
        CancellationToken cancellationToken = default);
}
