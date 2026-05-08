namespace PropelIQ.Api.Modules.Intake.Models;

/// <summary>
/// Holds the staged state of a conversational intake session.
/// Stored in Redis keyed by appointment ID with a 30-minute sliding TTL.
/// The patient reviews each item and applies accept/correct/reject decisions before final submit.
/// </summary>
public sealed class ConversationalIntakeSessionDto
{
    public Guid SessionId { get; init; } = Guid.NewGuid();

    public Guid AppointmentId { get; init; }

    /// <summary>
    /// Lifecycle status of the session.
    /// <list type="bullet">
    ///   <item><term>staging</term><description>AI candidates loaded, awaiting patient review.</description></item>
    ///   <item><term>confirming</term><description>Patient is actively reviewing items.</description></item>
    ///   <item><term>submitted</term><description>Final submit completed and IntakeRecord persisted.</description></item>
    ///   <item><term>manual_fallback</term><description>Patient switched to manual form; session is terminal.</description></item>
    /// </list>
    /// </summary>
    public string Status { get; set; } = "staging";

    public List<ConfirmedIntakeItemDto> Symptoms { get; init; } = [];
    public List<ConfirmedIntakeItemDto> Medications { get; init; } = [];
    public List<ConfirmedIntakeItemDto> Allergies { get; init; } = [];
    public List<ConfirmedIntakeItemDto> History { get; init; } = [];

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    /// <summary>Wall-clock expiry kept in session state for client display purposes.</summary>
    public DateTime ExpiresAt { get; init; } = DateTime.UtcNow.AddMinutes(30);
}
