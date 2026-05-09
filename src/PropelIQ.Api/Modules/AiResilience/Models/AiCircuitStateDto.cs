namespace PropelIQ.Api.Modules.AiResilience.Models;

/// <summary>
/// Read-only DTO representing current circuit breaker state and operational alerts.
/// Returned by circuit state APIs; also used internally for state transitions.
/// </summary>
public sealed record AiCircuitStateDto(
    /// <summary>
    /// Guid ID of the persisted health state entity.
    /// </summary>
    Guid Id,

    /// <summary>
    /// Current breaker state: "Closed" (normal), "Open" (failed), "HalfOpen" (testing).
    /// </summary>
    string State,

    /// <summary>
    /// Number of consecutive failures in the current 5-minute window.
    /// </summary>
    int ConsecutiveFailureCount,

    /// <summary>
    /// UTC timestamp of most recent failure within the window.
    /// </summary>
    DateTime? LastFailureAtUtc,

    /// <summary>
    /// UTC timestamp when circuit opened (if currently Open).
    /// </summary>
    DateTime? OpenedAtUtc,

    /// <summary>
    /// UTC timestamp of most recent state transition.
    /// </summary>
    DateTime LastTransitionAtUtc,

    /// <summary>
    /// Human-readable description of the last transition.
    /// </summary>
    string? TransitionReason,

    /// <summary>
    /// TRUE if an active, unacknowledged operational alert exists.
    /// </summary>
    bool IsAlertActive,

    /// <summary>
    /// UTC timestamp when the operational alert was created.
    /// </summary>
    DateTime? AlertCreatedAtUtc,

    /// <summary>
    /// User ID of Staff member who acknowledged/reset the circuit.
    /// </summary>
    string? AcknowledgedByUserId,

    /// <summary>
    /// UTC timestamp of acknowledgment or reset action.
    /// </summary>
    DateTime? AcknowledgedAtUtc,

    /// <summary>
    /// Reason provided during acknowledgment or reset.
    /// </summary>
    string? AcknowledgmentReason,

    /// <summary>
    /// Minutes remaining until half-open probe is eligible (if Open).
    /// </summary>
    int? MinutesUntilHalfOpenEligible
);

/// <summary>
/// Request payload for resetting circuit breaker to Closed state.
/// </summary>
public sealed record AiCircuitResetRequest(
    string Reason
);

/// <summary>
/// Request payload for acknowledging an operational alert.
/// </summary>
public sealed record AiCircuitAcknowledgeRequest(
    string Reason
);
