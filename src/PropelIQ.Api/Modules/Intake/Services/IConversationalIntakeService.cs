using PropelIQ.Api.Modules.Intake.Models;

namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>Result of a final intake submission.</summary>
public sealed record IntakeSubmitResult(Guid IntakeId, bool WasAlreadyConfirmed);

/// <summary>
/// Orchestrates the confirmation-first conversational intake workflow:
/// staging AI candidates → patient review → final submit → risk recalculation.
/// </summary>
public interface IConversationalIntakeService
{
    /// <summary>
    /// Creates a new Redis-backed review session from AI extraction candidates.
    /// Replaces any previous staging session for the same appointment.
    /// </summary>
    Task<ConversationalIntakeSessionDto> StageAsync(
        Guid appointmentId,
        string patientId,
        StageIntakeRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the current session state, or null when no session exists.</summary>
    Task<ConversationalIntakeSessionDto?> GetSessionAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies patient accept / correct / reject decisions to staged items.
    /// Rejected items are marked IsAccepted=false and will not be persisted on submit.
    /// </summary>
    Task<ConversationalIntakeSessionDto> ApplyDecisionsAsync(
        Guid appointmentId,
        string patientId,
        ConfirmItemsRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists only accepted items as an IntakeRecord (Source=AI, IsConfirmedByPatient=true),
    /// then triggers no-show risk recalculation. Idempotent on retries.
    /// </summary>
    Task<IntakeSubmitResult> SubmitAsync(
        Guid appointmentId,
        string patientId,
        string? sourceIpAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Transitions the session to manual_fallback state, preserving already-confirmed items
    /// so the manual intake form can be pre-populated. Does not create an IntakeRecord (AC-5).
    /// </summary>
    Task<ConversationalIntakeSessionDto?> SwitchToManualAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calls the AI sidecar with the patient's conversation messages, stages extraction
    /// candidates as a review session, and returns the combined extraction response.
    /// Never throws — all AI errors are captured in <see cref="ExtractConversationResponse.Status"/>.
    /// </summary>
    Task<ExtractConversationResponse> ExtractAndStageAsync(
        Guid appointmentId,
        string patientId,
        ExtractConversationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports confirmed conversational values into the canonical transition snapshot.
    /// Does not persist a final IntakeRecord.
    /// </summary>
    Task<IntakeModeSnapshotDto> ExportConfirmedSnapshotAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);
}
