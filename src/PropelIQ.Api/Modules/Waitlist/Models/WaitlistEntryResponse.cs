namespace PropelIQ.Api.Modules.Waitlist.Models;

public sealed record WaitlistEntryResponse(
    Guid WaitlistEntryId,
    DateOnly FromDate,
    DateOnly ToDate,
    string AppointmentType,
    string Status,
    int Position,
    DateTime CreatedAtUtc,
    DateTime? LastNotificationAttemptAtUtc,
    Guid? LastNotificationSlotId,
    int NotificationAttemptCount);