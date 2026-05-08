using PropelIQ.Api.Modules.Scheduling.Entities;

namespace PropelIQ.Api.Modules.Documents.Entities;

public class AppointmentConfirmationDocument
{
    public Guid DocumentId { get; set; } = Guid.NewGuid();
    public Guid AppointmentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public byte[] DocumentBytes { get; set; } = Array.Empty<byte>();
    public long FileSizeBytes { get; set; }
    public string StorageProvider { get; set; } = "Database";
    public string? Sha256Hash { get; set; }
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public Appointment Appointment { get; set; } = null!;
}
