namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// Handles persistence of patient-confirmed AI and manual intake records.
/// Only confirmed data is ever written to <c>IntakeRecord</c> (AC-3, AC-4).
/// </summary>
public interface IIntakeRecordService
{
    /// <summary>
    /// Persists an AI-sourced <c>IntakeRecord</c> with <c>Source = AI</c> and
    /// <c>IsConfirmedByPatient = true</c>, linked to the given appointment.
    /// Idempotent: returns the existing record ID if a confirmed record already exists.
    /// </summary>
    Task<Guid> PersistAiConfirmedAsync(
        Guid appointmentId,
        IReadOnlyList<string> symptoms,
        IReadOnlyList<string> medications,
        IReadOnlyList<string> allergies,
        IReadOnlyList<string> history,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns true when a confirmed <c>IntakeRecord</c> already exists for the appointment.
    /// Used for idempotency checks on retry scenarios.
    /// </summary>
    Task<bool> HasConfirmedIntakeAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists or updates a manual intake record with <c>Source = Manual</c> and
    /// <c>IsConfirmedByPatient = true</c> (AC-2).
    /// If a record already exists for this appointment, updates it (edit mode).
    /// If none exists, creates a new record (create mode).
    /// Returns the IntakeId and a flag indicating whether this was an update.
    /// </summary>
    Task<(Guid IntakeId, bool WasUpdate)> PersistManualIntakeAsync(
        Guid appointmentId,
        string? medicalHistory,
        string? medications,
        string? allergies,
        string? symptoms,
        string? vitals,
        CancellationToken cancellationToken = default);
}
