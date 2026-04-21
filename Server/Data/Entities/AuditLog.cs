namespace ClinIQ.Server.Data.Entities;

/// <summary>
/// Append-only security event log (DR-004).
///
/// Design invariants:
///   - No FK to <see cref="ApplicationUser"/> — rows must survive user deletion.
///   - The application service account is granted INSERT-only on this table
///     at the database level (enforced via PostgreSQL GRANT, not EF Core).
///   - EF Core never exposes an Update or Delete path for this entity.
///   - <see cref="Timestamp"/> is always set to <see cref="DateTime.UtcNow"/>
///     at construction time and is immutable thereafter.
///
/// Action constants: LoginSuccess | LoginFailure | InvalidTokenAttempt | Logout | TokenRefresh
/// </summary>
public sealed class AuditLog
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Nullable — events such as InvalidTokenAttempt may not map to a resolved user.
    /// Stored as a plain string (not a FK) so rows survive user deletion (DR-004).
    /// </summary>
    public string? UserId { get; init; }

    /// <summary>Event identifier: LoginSuccess | LoginFailure | InvalidTokenAttempt | Logout | TokenRefresh.</summary>
    public string Action { get; init; } = string.Empty;

    /// <summary>Domain area of the event, e.g. "Auth".</summary>
    public string ResourceType { get; init; } = string.Empty;

    /// <summary>Optional resource identifier relevant to the event (e.g. user ID on LoginSuccess).</summary>
    public string? ResourceId { get; init; }

    /// <summary>Client IP address extracted from the HTTP connection at event time.</summary>
    public string? IpAddress { get; init; }

    /// <summary>User-Agent header value at event time.</summary>
    public string? UserAgent { get; init; }

    /// <summary>UTC timestamp set at construction — immutable.</summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>Optional JSONB blob for structured supplementary context (e.g. failure reason).</summary>
    public string? AdditionalContext { get; init; }
}
