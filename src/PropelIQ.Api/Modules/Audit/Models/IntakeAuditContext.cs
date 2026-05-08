namespace PropelIQ.Api.Modules.Audit.Models;

/// <summary>
/// Structured audit payload for intake edit updates (AC-4).
/// Stored as JSONB in AuditLog.AdditionalContext to provide full context
/// for audit trails and compliance investigations.
/// Documents what was changed, from what to what, and why (by patient action).
/// </summary>
public record IntakeAuditContext
{
    /// <summary>
    /// The AppointmentId being edited, for audit trail correlation.
    /// </summary>
    public Guid AppointmentId { get; set; }

    /// <summary>
    /// The IntakeRecordId being edited, for direct entity tracing.
    /// </summary>
    public Guid IntakeRecordId { get; set; }

    /// <summary>
    /// Immutable source of the original intake (AI or Manual).
    /// Preserved unchanged during patient edits per AC-2.
    /// </summary>
    public string OriginalSource { get; set; } = string.Empty;

    /// <summary>
    /// Dictionary of changed fields with old and new values.
    /// Example: { "medications": { "old": "...", "new": "..." }, "allergies": { "old": "...", "new": "..." } }
    /// Null values are preserved in the diff for non-blocking field validation.
    /// </summary>
    public Dictionary<string, object>? ChangedFields { get; set; }

    /// <summary>
    /// Timestamp of the edit action, for precise audit event ordering.
    /// </summary>
    public DateTime EditedAt { get; set; }
}
