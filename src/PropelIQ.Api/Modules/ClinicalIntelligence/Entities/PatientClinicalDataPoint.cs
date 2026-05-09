using Pgvector;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

public class PatientClinicalDataPoint
{
    public Guid DataPointId { get; set; } = Guid.NewGuid();

    // FK -> AspNetUsers.Id (Identity string PK)
    public string PatientId { get; set; } = string.Empty;

    // FK -> ClinicalDocuments.DocumentId
    public Guid SourceDocumentId { get; set; }

    public DataCategory Category { get; set; }
    public string FieldName { get; set; } = string.Empty;

    // PHI value must be encrypted by application layer before write
    public string FieldValue { get; set; } = string.Empty;

    public bool IsDuplicate { get; set; } = false;

    public bool IsDedupPending { get; set; } = false;

    // Nullable self-reference to canonical data point in dedup chain
    public Guid? MergedIntoDataPointId { get; set; }

    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;

    // 768-dim embedding used by pgvector cosine similarity (<=>)
    public Vector? Embedding { get; set; }

    public AppUser Patient { get; set; } = null!;
    public ClinicalDocument SourceDocument { get; set; } = null!;
    public PatientClinicalDataPoint? MergedInto { get; set; }
}
