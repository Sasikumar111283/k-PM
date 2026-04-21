namespace ClinIQ.Server.Data.Entities;

/// <summary>
/// Append-only security event log (DR-004).
/// No FK to ApplicationUser — intentional so log rows survive user deletion.
/// Full EF Core mapping (no UPDATE / DELETE via DB trigger) applied in task_003.
/// </summary>
public sealed class AuditLog
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Nullable — some events (e.g. InvalidTokenAttempt) may not have a resolved user.</summary>
    public string? UserId { get; init; }

    /// <summary>Constant action name: LoginSuccess | LoginFailure | InvalidTokenAttempt | Logout.</summary>
    public string Action { get; init; } = string.Empty;

    public string ResourceType { get; init; } = string.Empty;

    public string? ResourceId { get; init; }

    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }

    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>Optional JSONB blob for additional structured context.</summary>
    public string? AdditionalContext { get; init; }
}
