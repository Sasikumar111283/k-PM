using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.Scheduling.Entities;

public class Appointment
{
    public Guid AppointmentId { get; set; } = Guid.NewGuid();

    // FK → AspNetUsers.Id (string — Identity PK convention)
    public string PatientId { get; set; } = string.Empty;

    public Guid SlotId { get; set; }

    // Nullable — populated only when the patient registers a preferred slot swap
    public Guid? PreferredSlotId { get; set; }

    public AppointmentType AppointmentType { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Draft;
    public DateTime? ArrivedAt { get; set; }
    public string? LateArrivalNote { get; set; }

    // AI-predicted no-show probability 0.0000–1.0000 (EP-006); null until scoring runs
    public decimal? NoShowRiskScore { get; set; }
    public NoShowRiskLevel? NoShowRiskLevel { get; set; }
    public bool IsNewPatient { get; set; }

    public string? InsurancePreCheckResult { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // xmin concurrency token is a PostgreSQL system column tracked as a shadow
    // property via UseXminAsConcurrencyToken() — no explicit column needed (DR-002, NFR-015).

    public AppUser Patient { get; set; } = null!;
    public AppointmentSlot Slot { get; set; } = null!;
    public AppointmentSlot? PreferredSlot { get; set; }
}
