using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Scheduling.Entities;

namespace PropelIQ.Api.Modules.Notifications.Entities;

public class NotificationLog
{
    public Guid NotificationId { get; set; } = Guid.NewGuid();
    public Guid AppointmentId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string RecipientContact { get; set; } = string.Empty;
    public MessageType MessageType { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
    public int AttemptCount { get; set; } = 0;
    public DateTime? LastAttemptAt { get; set; }
    public int? ReminderIntervalHours { get; set; }
    public bool IsHighRiskExtraReminder { get; set; }
    public string? AttemptContext { get; set; }

    public Appointment Appointment { get; set; } = null!;
}