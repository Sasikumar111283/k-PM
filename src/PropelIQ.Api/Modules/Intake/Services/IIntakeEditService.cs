using PropelIQ.Api.Modules.Audit.Models;
using PropelIQ.Api.Modules.Intake.Models;

namespace PropelIQ.Api.Modules.Intake.Services;

public interface IIntakeEditService
{
    /// <summary>
    /// Load a submitted intake record for edit mode, or return empty state if no record exists.
    /// AC-1: Returns HasExistingRecord=true only if an IntakeRecord with IsConfirmedByPatient=true exists.
    /// </summary>
    Task<IntakeEditLoadResponse> LoadIntakeForEditAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update an existing submitted intake record with new field values.
    /// AC-2: Preserves immutable Source and IsConfirmedByPatient.
    /// AC-2: Updates LastEditedAt to current UTC time.
    /// AC-3: Returns field-level validation errors as inline list without destructive value loss.
    /// AC-4: Prepares audit log entry for downstream persistence.
    /// </summary>
    Task<(IntakeEditResponse Response, IntakeAuditContext? AuditContext)> UpdateIntakeAsync(
        Guid appointmentId,
        string patientId,
        IntakeEditRequest request,
        CancellationToken cancellationToken = default);
}
