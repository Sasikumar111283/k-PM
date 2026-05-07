using Serilog.Context;
using System.Security.Claims;

namespace PropelIQ.Api.Infrastructure.Logging;

/// <summary>
/// Middleware that pushes the authenticated user's ID into the Serilog LogContext for every request.
/// Must be registered after UseAuthentication() so context.User is populated.
/// Satisfies AC-3: every request log event includes userId from the JWT sub claim.
/// Unauthenticated requests receive UserId = "anonymous".
/// </summary>
public class UserIdEnricherMiddleware
{
    private readonly RequestDelegate _next;

    public UserIdEnricherMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        using (LogContext.PushProperty("UserId", userId ?? "anonymous"))
        {
            await _next(context);
        }
    }
}
