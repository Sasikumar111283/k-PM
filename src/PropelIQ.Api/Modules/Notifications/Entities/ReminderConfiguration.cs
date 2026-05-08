using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Notifications.Entities;

public class ReminderConfiguration
{
    public Guid ConfigId { get; set; } = Guid.NewGuid();
    public AppointmentType AppointmentType { get; set; }
    public int ReminderIntervalHours { get; set; }
    public NotificationChannel Channel { get; set; }
    public string MessageTemplate { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}