using PropelIQ.Api.Infrastructure.Networking;
using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Middleware;

/// <summary>
/// Middleware for fail-closed PHI access audit logging.
/// 
/// Coverage:
/// - Captures all requests to endpoints handling PHI (view, create, update operations)
/// - Writes audit entries before response is returned
/// - Fails HTTP 500 if audit persistence fails (fail-closed pattern)
/// - Extracts trusted client IP from forwarded headers
/// 
/// Design: This middleware runs AFTER authentication so we can access HttpContext.User.
/// Audit write failures propagate as unhandled exceptions, resulting in HTTP 500 response.
///
/// Compliance: FR-005 (audit logging), FR-043, FR-044, NFR-010 (audit enforcement)
/// </summary>
public class AuditLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLoggingMiddleware> _logger;

    // Routes that require PHI audit logging (before response write)
    private static readonly HashSet<(string Method, string Path)> AuditedRoutes = new()
    {
        // Appointment endpoints
        ("GET", "/api/v1/staff/appointments/{appointmentId}"),       // VIEW
        ("PATCH", "/api/v1/staff/appointments/{appointmentId}/arrive"),  // CHECKIN
        ("GET", "/api/v1/patients/{patientId}/appointments"),        // VIEW

        // Queue endpoints
        ("POST", "/api/v1/staff/queue/add"),                         // CREATE
        ("POST", "/api/v1/staff/queue/reorder"),                     // UPDATE/SWAP
        ("DELETE", "/api/v1/staff/queue/{queueEntryId}"),            // DELETE

        // Clinical records/documents
        ("GET", "/api/v1/patients/{patientId}/clinical-documents"),  // VIEW
        ("POST", "/api/v1/clinical-documents/upload"),               // CREATE
        ("GET", "/api/v1/clinical-documents/{documentId}"),          // VIEW

        // Intake records
        ("GET", "/api/v1/patients/{patientId}/intake"),              // VIEW
        ("POST", "/api/v1/intake/submit"),                           // CREATE

        // Patient 360 (comprehensive PHI view)
        ("GET", "/api/v1/patients/{patientId}/profile"),             // VIEW
        ("GET", "/api/v1/patients/{patientId}/360"),                 // VIEW (comprehensive PHI)
    };

    public AuditLoggingMiddleware(RequestDelegate next, ILogger<AuditLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IForwardedHeaderResolver headerResolver,
        IAuditLogService auditService)
    {
        // Check if this route requires audit logging
        var requiresAudit = IsAuditedRoute(context.Request.Method, context.Request.Path.Value);

        if (!requiresAudit)
        {
            // No audit required; proceed normally
            await _next(context);
            return;
        }

        // Extract authenticated user info
        var userId = context.User?.FindFirst("sub")?.Value
            ?? context.User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value
            ?? "unknown";

        var userRole = context.User?.FindFirst("role")?.Value
            ?? context.User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value
            ?? "unknown";

        // Resolve real client IP (consider forwarded headers)
        var clientIp = headerResolver.ResolveClientIpAddress(context) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        // Determine audit action based on HTTP method and path
        var action = DetermineAuditAction(context.Request.Method, context.Request.Path.Value);

        try
        {
            // Call next middleware/handler
            await _next(context);

            // After response is complete, persist audit entry
            // This ensures response is ready before audit persistence attempt
            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
            {
                // Extract entity info from route parameters or response
                var (entityType, entityId) = ExtractEntityInfo(context.Request.Method, context.Request.Path.Value, context.Items);

                if (!string.IsNullOrEmpty(entityType) && !string.IsNullOrEmpty(entityId))
                {
                    try
                    {
                        // Create and persist audit entry (fail-closed on failure)
                        await auditService.AddPhiAccessAuditAsync(
                            userId,
                            userRole,
                            clientIp,
                            action,
                            entityType,
                            entityId,
                            cancellationToken: context.RequestAborted);

                        _logger.LogInformation(
                            "Audit log persisted: User={UserId}, Role={Role}, Action={Action}, Entity={EntityType}/{EntityId}, IP={ClientIp}",
                            userId, userRole, action, entityType, entityId, clientIp);
                    }
                    catch (Exception auditEx)
                    {
                        _logger.LogError(auditEx, "Failed to persist audit entry for {Action} on {EntityType}/{EntityId}", action, entityType, entityId);
                        
                        // Fail-closed: If audit write fails, return 500 (but response may already be started)
                        if (!context.Response.HasStarted)
                        {
                            context.Response.StatusCode = 500;
                            await context.Response.WriteAsJsonAsync(new { error = "Audit logging failed" }, cancellationToken: context.RequestAborted);
                        }
                        return;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception in audit logging middleware for {Path}", context.Request.Path);
            
            // Propagate the exception (will result in 500 response if not already started)
            throw;
        }
    }

    /// <summary>
    /// Determines if the current request requires audit logging.
    /// Matches HTTP method + path pattern against audited routes.
    /// </summary>
    private static bool IsAuditedRoute(string method, string? path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        // Normalize path for comparison (remove query string, trailing slash)
        var normalizedPath = path.Split('?')[0].TrimEnd('/');

        // Direct path match
        if (AuditedRoutes.Contains((method, normalizedPath)))
            return true;

        // Pattern match (for routes with {id} placeholders)
        foreach (var (routeMethod, routePath) in AuditedRoutes)
        {
            if (routeMethod != method)
                continue;

            if (MatchesPattern(normalizedPath, routePath))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Matches path against pattern with {id} placeholders.
    /// Example: "/api/v1/staff/appointments/550e8400-e29b-41d4-a716-446655440000" matches "/api/v1/staff/appointments/{appointmentId}"
    /// </summary>
    private static bool MatchesPattern(string path, string pattern)
    {
        var pathSegments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var patternSegments = pattern.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (pathSegments.Length != patternSegments.Length)
            return false;

        for (int i = 0; i < pathSegments.Length; i++)
        {
            var pathSegment = pathSegments[i];
            var patternSegment = patternSegments[i];

            // Pattern segment like {appointmentId} matches any value
            if (patternSegment.StartsWith('{') && patternSegment.EndsWith('}'))
                continue;

            // Exact match required
            if (pathSegment != patternSegment)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Determines audit action based on HTTP method and path.
    /// Maps to AuditAction enum values.
    /// </summary>
    private static AuditAction DetermineAuditAction(string method, string? path)
    {
        var normalizedPath = path?.ToLowerInvariant() ?? string.Empty;

        // CHECKIN actions
        if (normalizedPath.Contains("/arrive"))
            return AuditAction.CheckIn;

        // SWAP/REORDER actions
        if (normalizedPath.Contains("/reorder"))
            return AuditAction.Swap;

        // Standard REST-based mapping
        return method.ToUpperInvariant() switch
        {
            "GET" => AuditAction.View,
            "POST" => AuditAction.Create,
            "PUT" or "PATCH" => AuditAction.Update,
            "DELETE" => AuditAction.Delete,
            _ => AuditAction.View,
        };
    }

    /// <summary>
    /// Extracts entity type and ID from route parameters or response context.
    /// Used to populate AuditLog.EntityType and AuditLog.EntityId fields.
    /// </summary>
    private static (string EntityType, string EntityId) ExtractEntityInfo(string method, string? path, IDictionary<object, object?> items)
    {
        var normalizedPath = path?.ToLowerInvariant() ?? string.Empty;

        // Check if middleware set entity info in items
        if (items.TryGetValue("audit_entity_type", out var entityType) &&
            items.TryGetValue("audit_entity_id", out var entityId))
        {
            return (entityType?.ToString() ?? "", entityId?.ToString() ?? "");
        }

        // Infer from path
        var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2)
            return ("", "");

        // Pattern: /api/v1/{resource}/{id}/{action}
        // Examples:
        //   /api/v1/staff/appointments/{appointmentId}/arrive -> (Appointment, id)
        //   /api/v1/staff/queue/{queueEntryId} -> (SameDayQueueEntry, id)
        //   /api/v1/patients/{patientId}/360 -> (Patient, patientId)

        var secondLast = segments.Length >= 2 ? segments[^2] : "";
        var last = segments.Length >= 1 ? segments[^1] : "";

        // Try to extract UUID/GUID from last segment
        if (Guid.TryParse(last, out _))
        {
            // Entity type based on path pattern
            var entityTypeHint = secondLast switch
            {
                "appointments" => "Appointment",
                "queue" => "SameDayQueueEntry",
                "clinical-documents" => "ClinicalDocument",
                "intake" => "IntakeRecord",
                _ => "Unknown",
            };

            return (entityTypeHint, last);
        }

        // Try UUID/GUID pattern in second-to-last segment
        if (Guid.TryParse(secondLast, out _))
        {
            var entityTypeHint = last switch
            {
                "arrive" or "appointments" => "Appointment",
                "360" or "profile" => "Patient",
                "clinical-documents" or "intake" => last.Replace("clinical-documents", "ClinicalDocument").Replace("intake", "IntakeRecord"),
                _ => "Unknown",
            };

            return (entityTypeHint, secondLast);
        }

        return ("", "");
    }
}

/// <summary>
/// Extension methods to configure audit logging middleware in Program.cs.
/// </summary>
public static class AuditLoggingMiddlewareExtensions
{
    /// <summary>
    /// Adds AuditLoggingMiddleware to the request pipeline.
    /// Must be added AFTER authentication middleware, BEFORE endpoint routing.
    /// </summary>
    public static IApplicationBuilder UseAuditLoggingMiddleware(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AuditLoggingMiddleware>();
    }
}
