namespace PropelIQ.Api.Modules.WalkIn.Contracts;

public sealed record CreateWalkInBookingResponse(
    bool Success,
    string Code,
    string Message,
    Guid? AppointmentId,
    Guid? QueueEntryId,
    int? QueuePosition,
    Guid? AssignedSlotId,
    string? AppointmentStatus,
    string? PatientId,
    bool AccountCreated,
    string? AccountFailureCode,
    string? AccountFailureMessage);
