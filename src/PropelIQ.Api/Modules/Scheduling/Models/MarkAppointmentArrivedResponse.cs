namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record MarkAppointmentArrivedResponse(
    bool Success,
    string Code,
    string Message,
    Guid AppointmentId,
    string? AppointmentStatus,
    DateTime? ArrivedAtUtc,
    string? LateArrivalNote,
    bool Idempotent);