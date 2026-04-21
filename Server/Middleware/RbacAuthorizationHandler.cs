using System.Security.Claims;
using ClinIQ.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace ClinIQ.Server.Middleware;

public sealed class RbacAuthorizationHandler : IAuthorizationMiddlewareResultHandler
{
    private const string AccessDeniedBody = "{\"error\":\"Access denied — insufficient role permissions\"}";

    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (!authorizeResult.Forbidden)
        {
            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var auditLog = context.RequestServices.GetRequiredService<IAuditLogService>();
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();
        var userAgent = context.Request.Headers.UserAgent.ToString();

        await auditLog.LogAsync(
            AuditLogService.UnauthorizedAccessAttempt,
            resourceType: "API",
            userId: userId,
            ipAddress: ipAddress,
            userAgent: userAgent,
            resourceId: context.Request.Path.Value);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(AccessDeniedBody);
    }
}