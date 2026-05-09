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

    /// <summary>
    /// Opaque identifier for the AI processing run that generated this suggestion.
    /// Used as part of the idempotency key to prevent duplicate records within the same run.
    /// Nullable for backward compatibility with records created before run tracking was introduced.
    /// </summary>
    public string? ProcessingRunId { get; set; }

    /// <summary>UTC timestamp when the suggestion was ingested from the AI sidecar payload.</summary>
    public DateTime SuggestedAt { get; set; } = DateTime.UtcNow;

    public StaffCodeAction StaffAction { get; set; } = StaffCodeAction.Pending;
    public string? StaffSubstituteCode { get; set; }

    /// <summary>Optional free-text reason captured when a suggestion is rejected (AC-2 / us_044).</summary>
    public string? RejectReason { get; set; }

    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public AppUser Patient { get; set; } = null!;
    public ClinicalDocument SourceDocument { get; set; } = null!;
    public AppUser? Reviewer { get; set; }
}
