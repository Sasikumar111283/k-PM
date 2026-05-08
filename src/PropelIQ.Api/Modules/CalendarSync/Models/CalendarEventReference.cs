namespace PropelIQ.Api.Modules.CalendarSync.Models;

public class CalendarEventReference
{
    public Guid EventReferenceId { get; set; } = Guid.NewGuid();
    public Guid AppointmentId { get; set; }
    public CalendarProvider Provider { get; set; }
    public string ExternalEventId { get; set; } = string.Empty;
    public string ExternalCalendarId { get; set; } = "primary";
    public DateTime LastSyncedAtUtc { get; set; } = DateTime.UtcNow;
    public string LastSyncStatus { get; set; } = "Synced";
    public string? LastSyncError { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
