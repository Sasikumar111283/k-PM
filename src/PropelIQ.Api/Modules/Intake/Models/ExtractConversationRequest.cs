using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Patient conversation messages sent to the backend for AI extraction.
/// The backend proxies these to the internal AI sidecar (AIR-S01: no PHI leaves localhost).
/// </summary>
public sealed class ExtractConversationRequest
{
    [Required]
    [MinLength(1)]
    public List<string> PatientMessages { get; init; } = [];

    /// <summary>Optional client-generated conversation identifier for correlation.</summary>
    [MaxLength(64)]
    public string? ConversationId { get; init; }
}
