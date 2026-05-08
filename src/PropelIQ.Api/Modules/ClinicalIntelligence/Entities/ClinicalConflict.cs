using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

public class ClinicalConflict
{
    public Guid ConflictId { get; set; } = Guid.NewGuid();
    public string PatientId { get; set; } = string.Empty;

    public ConflictType ConflictType { get; set; }
    public ConflictSeverity Severity { get; set; }

    public Guid DataPointId_A { get; set; }
    public Guid DataPointId_B { get; set; }

    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
    public bool IsAcknowledged { get; set; } = false;
    public string? AcknowledgedBy { get; set; }

    public AppUser Patient { get; set; } = null!;
    public PatientClinicalDataPoint DataPointA { get; set; } = null!;
    public PatientClinicalDataPoint DataPointB { get; set; } = null!;
    public AppUser? Acknowledger { get; set; }
}
