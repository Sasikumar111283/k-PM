namespace PropelIQ.Api.Modules.UserManagement.Entities;

/// <summary>
/// INSERT-only immutable audit log for security events (FR-005).
/// Application code must never call Update or Remove on this entity.
/// </summary>
public class SecurityAuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // e.g., "LOGIN_FAILED", "ACCOUNT_LOCKED", "TOKEN_REPLAY"
    public string Action { get; set; } = string.Empty;

    public string? ActorUserId { get; set; }
    public string? AffectedUserId { get; set; }
    public string? IpAddress { get; set; }

    // JSON blob for structured context (familyId, email, etc.)
    public string? Details { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
