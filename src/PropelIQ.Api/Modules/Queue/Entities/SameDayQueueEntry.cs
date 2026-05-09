namespace PropelIQ.Api.Modules.Queue.Entities;

public sealed class SameDayQueueEntry
{
    public Guid QueueEntryId { get; set; } = Guid.NewGuid();
    public Guid AppointmentId { get; set; }
    public string PatientId { get; set; } = string.Empty;
    public Guid? SlotId { get; set; }
    public DateOnly QueueDate { get; set; }
    public int QueuePosition { get; set; }
    public SameDayQueueStatus Status { get; set; } = SameDayQueueStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // PostgreSQL xmin row version mapped in configuration for optimistic concurrency.
    public uint RowVersion { get; set; }
}
