using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

public class MedicalCodeSuggestion
{
    public Guid SuggestionId { get; set; } = Guid.NewGuid();
    public string PatientId { get; set; } = string.Empty;
    public Guid SourceDocumentId { get; set; }

    public MedicalCodeType CodeType { get; set; }
    public string CodeValue { get; set; } = string.Empty;
    public string CodeDescription { get; set; } = string.Empty;
    public decimal ConfidenceScore { get; set; }
    public string ExtractedTextSnippet { get; set; } = string.Empty;

    public StaffCodeAction StaffAction { get; set; } = StaffCodeAction.Pending;
    public string? StaffSubstituteCode { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public AppUser Patient { get; set; } = null!;
    public ClinicalDocument SourceDocument { get; set; } = null!;
    public AppUser? Reviewer { get; set; }
}
