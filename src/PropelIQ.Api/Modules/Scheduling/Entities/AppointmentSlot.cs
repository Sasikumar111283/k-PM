using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Scheduling.Entities;

public class AppointmentSlot
{
    public Guid SlotId { get; set; } = Guid.NewGuid();
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public SlotStatus Status { get; set; } = SlotStatus.Available;

    // xmin concurrency token is a PostgreSQL system column tracked as a shadow
    // property via UseXminAsConcurrencyToken() — no explicit column needed (AC-4, NFR-015).

    public ICollection<Appointment> Appointments { get; set; } = [];
    public ICollection<Appointment> PreferredByAppointments { get; set; } = [];
}
