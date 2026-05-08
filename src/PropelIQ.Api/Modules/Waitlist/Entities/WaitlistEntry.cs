using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.Waitlist.Entities;

public class WaitlistEntry
{
    public Guid WaitlistEntryId { get; set; } = Guid.NewGuid();
    public string PatientId { get; set; } = string.Empty;
    public DateOnly DesiredFromDate { get; set; }
    public DateOnly DesiredToDate { get; set; }
    public AppointmentType AppointmentType { get; set; } = AppointmentType.InPerson;
    public WaitlistEntryStatus Status { get; set; } = WaitlistEntryStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RemovedAtUtc { get; set; }
    public DateTime? LastNotificationAttemptAtUtc { get; set; }
    public Guid? LastNotificationSlotId { get; set; }
    public int NotificationAttemptCount { get; set; }

    public AppUser Patient { get; set; } = null!;
}