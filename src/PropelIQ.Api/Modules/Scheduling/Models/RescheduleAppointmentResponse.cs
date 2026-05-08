namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record RescheduleAppointmentResponse(
    bool Success,
    string Code,
    string Message,
    Guid OriginalAppointmentId,
    Guid? NewAppointmentId,
    Guid? NewSlotId,
    string? AppointmentStatus);