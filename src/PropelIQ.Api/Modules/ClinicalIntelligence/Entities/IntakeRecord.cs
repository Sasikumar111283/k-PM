using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.Scheduling.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

public class IntakeRecord
{
    public Guid IntakeId { get; set; } = Guid.NewGuid();
    public Guid AppointmentId { get; set; }
    public IntakeSource Source { get; set; }

    // JSONB columns — application layer serialises/deserialises; PostgreSQL validates JSON on write (AC-4)
    public string? Vitals { get; set; }
    public string? MedicalHistory { get; set; }
    public string? Medications { get; set; }
    public string? Allergies { get; set; }
    public string? Symptoms { get; set; }

    // Default false — AI-sourced records are unconfirmed until patient explicitly reviews (AC-3)
    public bool IsConfirmedByPatient { get; set; } = false;

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastEditedAt { get; set; } = DateTime.UtcNow;

    public Appointment Appointment { get; set; } = null!;
}
