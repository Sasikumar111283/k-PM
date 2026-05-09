namespace PropelIQ.Api.Modules.AiResilience.Entities;

/// <summary>
/// Persisted circuit breaker state for the AI clinical pipeline.
/// Tracks breaker state (Closed/Open/HalfOpen), failure streak, transition history,
/// and operational alert acknowledgment. Survives application restart via PostgreSQL.
/// </summary>
public class AiPipelineHealthState
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Current circuit breaker state: Closed (normal), Open (failed), HalfOpen (testing).
    /// </summary>
    public string State { get; set; } = "Closed";

    /// <summary>
    /// Number of consecutive AI pipeline failures within the current 5-minute window.
    /// Reset to 0 when circuit is closed or time window resets.
    /// </summary>
    public int ConsecutiveFailureCount { get; set; } = 0;

    /// <summary>
    /// UTC timestamp of the most recent failure. Used to calculate 5-minute failure window.
    /// </summary>
    public DateTime? LastFailureAtUtc { get; set; }

    /// <summary>
    /// UTC timestamp when circuit transitioned to Open state.
    /// Used to determine half-open eligibility (after 10 minutes).
    /// </summary>
    public DateTime? OpenedAtUtc { get; set; }

    /// <summary>
    /// UTC timestamp of most recent state transition (for audit/observability).
    /// </summary>
    public DateTime LastTransitionAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Description of the last state transition (e.g., "Opened after 3 consecutive failures").
    /// </summary>
    public string? TransitionReason { get; set; }

    /// <summary>
    /// TRUE if an operational alert has been emitted and NOT yet acknowledged by Staff.
    /// FALSE after manual reset or acknowledgment.
    /// </summary>
    public bool IsAlertActive { get; set; } = false;

    /// <summary>
    /// UTC timestamp when alert was created. Used to track alert age in UI.
    /// </summary>
    public DateTime? AlertCreatedAtUtc { get; set; }

    /// <summary>
    /// Identity of the Staff member who acknowledged or reset the circuit.
    /// NULL if no acknowledgment yet.
    /// </summary>
    public string? AcknowledgedByUserId { get; set; }

    /// <summary>
    /// UTC timestamp of acknowledgment or manual reset.
    /// </summary>
    public DateTime? AcknowledgedAtUtc { get; set; }

    /// <summary>
    /// Reason provided during acknowledgment or reset.
    /// </summary>
    public string? AcknowledgmentReason { get; set; }
}
