using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

public class ClinicalDocument
{
    public Guid DocumentId { get; set; } = Guid.NewGuid();

    // FK -> AspNetUsers.Id (Identity string PK)
    public string PatientId { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    // PHI path placeholder; application layer encrypts before persistence
    public string StoragePath { get; set; } = string.Empty;

    // FK -> AspNetUsers.Id (Identity string PK)
    public string UploadedBy { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DocumentProcessingStatus ProcessingStatus { get; set; } = DocumentProcessingStatus.Queued;
    public DateTime? ProcessingCompletedAt { get; set; }

    // Distinct nav names disambiguate dual FK relationships to AppUser
    public AppUser Patient { get; set; } = null!;
    public AppUser Uploader { get; set; } = null!;
}
