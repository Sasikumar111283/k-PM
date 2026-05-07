using Hangfire.Dashboard;

namespace PropelIQ.Api.Infrastructure.Jobs;

/// <summary>
/// Restricts the Hangfire dashboard to Admin-role authenticated users only (OWASP A01).
/// Unauthenticated or non-Admin requests to /hangfire are rejected.
/// </summary>
public class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        return httpContext.User.Identity?.IsAuthenticated == true
            && httpContext.User.IsInRole("Admin");
    }
}
