namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record RescheduleContextResponse(
    Guid AppointmentId,
    string AppointmentType,
    Guid CurrentSlotId,
    DateTime CurrentSlotStartDateTimeUtc,
    DateTime CurrentSlotEndDateTimeUtc,
    string SlotSearchPath);