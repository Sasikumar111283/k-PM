using PropelIQ.Api.Modules.Intake.Models;

namespace PropelIQ.Api.Modules.Intake.Services;

public interface IIntakeModeTransitionService
{
    Task<IntakeModeSnapshotDto> ExportAiToManualAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);

    Task<IntakeModeSnapshotDto> ExportManualToAiAsync(
        Guid appointmentId,
        string patientId,
        ManualCarryoverRequest request,
        CancellationToken cancellationToken = default);

    Task<IntakeModeSnapshotDto?> RestoreSnapshotAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);
}
