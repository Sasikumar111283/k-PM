using System.Security.Claims;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Middleware;

public sealed class AuthenticationExceptionMiddleware
{
    private static readonly HashSet<string> KnownRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Patient",
        "Staff",
        "Admin",
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<AuthenticationExceptionMiddleware> _logger;

    public AuthenticationExceptionMiddleware(
        RequestDelegate next,
        ILogger<AuthenticationExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        if (context.Response.HasStarted || !string.IsNullOrWhiteSpace(context.Response.ContentType))
        {
            return;
        }

        if (context.Response.StatusCode == StatusCodes.Status401Unauthorized)
        {
            context.Response.ContentType = "application/json";

            if ((context.Items.TryGetValue("AuthTokenExpired", out var expired) && expired is true)
                || (context.Items.TryGetValue("AuthTokenRevoked", out var revoked) && revoked is true))
            {
                await context.Response.WriteAsJsonAsync(SessionExpiredResponse.CreateDefault());
                return;
            }

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized.",
                code = "UNAUTHORIZED",
            });
            return;
        }

        if (context.Response.StatusCode != StatusCodes.Status403Forbidden)
        {
            return;
        }

        var roleClaim = context.User.FindFirstValue(ClaimTypes.Role);
        if (!string.IsNullOrWhiteSpace(roleClaim) && !KnownRoles.Contains(roleClaim))
        {
            _logger.LogWarning(
                "Unknown role claim rejected. Role={Role}, TraceId={TraceId}, UserId={UserId}",
                roleClaim,
                context.TraceIdentifier,
                context.User.FindFirstValue(ClaimTypes.NameIdentifier));

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Access denied.",
                code = "UNKNOWN_ROLE",
            });
            return;
        }

        await context.Response.WriteAsJsonAsync(new
        {
            error = "Access denied.",
            code = "FORBIDDEN",
        });
    }
}
