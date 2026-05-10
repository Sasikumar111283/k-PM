using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// Server-side resource access guard for route-bound resources.
/// Prevents patients from accessing resources owned by other users.
/// Staff/Admin are allowed for operational access use cases.
/// </summary>
public sealed class ResourceAccessHandler : AuthorizationHandler<ResourceOwnerOrPrivilegedRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceOwnerOrPrivilegedRequirement requirement)
    {
        var role = context.User.FindFirstValue(ClaimTypes.Role);
        if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
            || string.Equals(role, "Staff", StringComparison.OrdinalIgnoreCase))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            context.Fail();
            return Task.CompletedTask;
        }

        var routeValues = ExtractRouteValues(context.Resource);
        var patientId = routeValues.TryGetValue("patientId", out var patient) ? patient : null;
        var resourceUserId = routeValues.TryGetValue("userId", out var user) ? user : null;

        var ownedResource = !string.IsNullOrWhiteSpace(patientId) && string.Equals(patientId, userId, StringComparison.Ordinal)
            || !string.IsNullOrWhiteSpace(resourceUserId) && string.Equals(resourceUserId, userId, StringComparison.Ordinal);

        if (ownedResource)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        context.Fail();
        return Task.CompletedTask;
    }

    private static Dictionary<string, string> ExtractRouteValues(object? resource)
    {
        if (resource is HttpContext httpContext)
        {
            return httpContext.Request.RouteValues
                .Where(kvp => kvp.Value is not null)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase);
        }

        if (resource is AuthorizationFilterContext mvcContext)
        {
            return mvcContext.RouteData.Values
                .Where(kvp => kvp.Value is not null)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value!.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase);
        }

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
