using ClinIQ.Server.Data;
using ClinIQ.Server.Data.Entities;

namespace ClinIQ.Server.Services;

/// <summary>
/// Append-only audit log writer (DR-004).
/// Uses INSERT-only pattern — no Update or Delete operations on AuditLog rows.
/// DB-level service account privileges enforce this at the database layer (task_003).
/// </summary>
public sealed class AuditLogService : IAuditLogService
{
    public const string LoginSuccess = "LoginSuccess";
    public const string LoginFailure = "LoginFailure";
    public const string InvalidTokenAttempt = "InvalidTokenAttempt";
    public const string Logout = "Logout";
    public const string TokenRefresh = "TokenRefresh";
    public const string UnauthorizedAccessAttempt = "UnauthorizedAccessAttempt";

    private readonly AppDbContext _db;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(AppDbContext db, ILogger<AuditLogService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task LogAsync(
        string action,
        string resourceType,
        string? userId,
        string? ipAddress,
        string? userAgent,
        string? additionalContext = null,
        string? resourceId = null)
    {
        var entry = new AuditLog
        {
            UserId = userId,
            Action = action,
            ResourceType = resourceType,
            ResourceId = resourceId,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            AdditionalContext = additionalContext,
            Timestamp = DateTime.UtcNow
        };

        _db.AuditLogs.Add(entry);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Audit log failure must not break the calling request — log internally only.
            _logger.LogError(ex, "Failed to persist audit log entry. Action={Action} UserId={UserId}", action, userId);
        }
    }
}
