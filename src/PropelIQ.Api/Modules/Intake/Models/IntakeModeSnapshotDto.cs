namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Canonical intake snapshot used for mode handoff and interrupted-session restore.
/// It intentionally does not persist a final IntakeRecord.
/// </summary>
public sealed class IntakeModeSnapshotDto
{
    public Guid AppointmentId { get; init; }

    /// <summary>Values: conversational | manual</summary>
    public string ActiveMode { get; set; } = "conversational";

    public DateTime LastUpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public string? MedicalHistory { get; set; }
    public string? Medications { get; set; }
    public string? Allergies { get; set; }
    public string? Symptoms { get; set; }
    public string? Vitals { get; set; }

    public List<string> HistoryItems { get; init; } = [];
    public List<string> MedicationItems { get; init; } = [];
    public List<string> AllergyItems { get; init; } = [];
    public List<string> SymptomItems { get; init; } = [];

    public List<IntakeTransitionNoteDto> Notes { get; init; } = [];
}

/// <summary>
/// Lightweight carryover payload for manual-to-AI mode handoff.
/// Fields are optional to support interrupted in-progress sessions.
/// </summary>
public sealed class ManualCarryoverRequest
{
    public string? MedicalHistory { get; init; }
    public string? Medications { get; init; }
    public string? Allergies { get; init; }
    public string? Symptoms { get; init; }
    public string? Vitals { get; init; }
}
