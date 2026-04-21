namespace ClinIQ.Server.Data.Entities;

/// <summary>
/// PHI-scoped sub-record linked 1:1 to <see cref="ApplicationUser"/>.
/// Only exists for users with Role = "Patient".
///
/// HIPAA / DR-005 encryption note:
///   <see cref="DateOfBirth"/> and <see cref="InsuranceId"/> contain PHI and
///   MUST be encrypted at the service layer using ASP.NET Core
///   <c>IDataProtector</c> before writing to this table, and decrypted after
///   reading. The database column stores only the ciphertext string.
///   Columns are annotated with an XML comment to signal this requirement.
///
/// DR-004: This table has no audit trigger requirement (AuditLog covers
///   auth events). Column-level encryption is the PHI protection mechanism.
/// </summary>
public sealed class PatientProfile
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>FK → <see cref="ApplicationUser.Id"/>. Unique (1:1 enforced by DB index).</summary>
    public string UserId { get; init; } = string.Empty;

    // Navigation property back to the owner.
    public ApplicationUser? User { get; init; }

    /// <summary>
    /// Date of birth stored as a ciphertext string (DR-005).
    /// Encrypted via IDataProtector before write; decrypted after read.
    /// Plain-text format (before encryption): ISO 8601 date "YYYY-MM-DD".
    /// </summary>
    public string? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? PreferredLanguage { get; set; }

    /// <summary>
    /// Insurance identifier stored as ciphertext (DR-005).
    /// Encrypted via IDataProtector before write; decrypted after read.
    /// </summary>
    public string? InsuranceId { get; set; }

    public string? InsuranceName { get; set; }

    /// <summary>Emergency contact free-text (name and phone). Not encrypted — non-PHI.</summary>
    public string? EmergencyContact { get; set; }
}
