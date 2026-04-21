namespace ClinIQ.Server.Services;

/// <summary>
/// Defines append-only security event logging operations (DR-004).
/// All implementations must never update or delete existing AuditLog rows.
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Persists a security event to the append-only AuditLog table.
    /// </summary>
    /// <param name="action">Event name constant: LoginSuccess | LoginFailure | InvalidTokenAttempt | Logout.</param>
    /// <param name="resourceType">Domain area, e.g. "Auth".</param>
    /// <param name="userId">Resolved user ID; null if the user could not be identified.</param>
    /// <param name="ipAddress">Client IP address from the request context.</param>
    /// <param name="userAgent">User-Agent header value.</param>
    /// <param name="additionalContext">Optional JSON string for extra structured context.</param>
    /// <param name="resourceId">Optional resource identifier, such as the attempted route path.</param>
    Task LogAsync(
        string action,
        string resourceType,
        string? userId,
        string? ipAddress,
        string? userAgent,
        string? additionalContext = null,
        string? resourceId = null);
}
