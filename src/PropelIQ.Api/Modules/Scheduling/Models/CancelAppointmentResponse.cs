namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record CancelAppointmentResponse(
    bool Success,
    string Code,
    string Message,
    Guid AppointmentId,
    string? AppointmentStatus,
    Guid? ReleasedSlotId);