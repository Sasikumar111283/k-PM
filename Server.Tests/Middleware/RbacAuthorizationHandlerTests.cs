using System.Net;
using System.Security.Claims;
using System.Text;
using ClinIQ.Server.Middleware;
using ClinIQ.Server.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinIQ.Server.Tests.Middleware;

public sealed class RbacAuthorizationHandlerTests
{
    [Fact]
    public async Task HandleAsync_ReturnsForbiddenJsonAndAuditLog_ForForbiddenResults()
    {
        var auditLog = new RecordingAuditLogService();
        var services = new ServiceCollection()
            .AddSingleton<IAuditLogService>(auditLog)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services,
            Response = { Body = new MemoryStream() },
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "user-123"),
                new Claim(ClaimTypes.Role, "Patient")
            ], "Bearer"))
        };

        httpContext.Request.Path = "/api/v1/queue";
        httpContext.Request.Headers.UserAgent = "xunit";
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");

        var handler = new RbacAuthorizationHandler();

        await handler.HandleAsync(
            _ => Task.CompletedTask,
            httpContext,
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(),
            PolicyAuthorizationResult.Forbid());

        httpContext.Response.Body.Position = 0;
        using var reader = new StreamReader(httpContext.Response.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();

        Assert.Equal(StatusCodes.Status403Forbidden, httpContext.Response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", httpContext.Response.ContentType);
        Assert.Equal("{\"error\":\"Access denied — insufficient role permissions\"}", body);

        var entry = Assert.Single(auditLog.Entries);
        Assert.Equal(AuditLogService.UnauthorizedAccessAttempt, entry.Action);
        Assert.Equal("API", entry.ResourceType);
        Assert.Equal("/api/v1/queue", entry.ResourceId);
        Assert.Equal("user-123", entry.UserId);
        Assert.Equal("127.0.0.1", entry.IpAddress);
        Assert.Equal("xunit", entry.UserAgent);
    }

    [Fact]
    public async Task HandleAsync_DelegatesChallengeHandling_ForChallengeResults()
    {
        var auditLog = new RecordingAuditLogService();
        var services = new ServiceCollection()
            .AddSingleton<IAuditLogService>(auditLog)
            .AddSingleton<IAuthenticationService, StubAuthenticationService>()
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services,
            Response = { Body = new MemoryStream() }
        };

        var handler = new RbacAuthorizationHandler();

        await handler.HandleAsync(
            _ => Task.CompletedTask,
            httpContext,
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(),
            PolicyAuthorizationResult.Challenge());

        Assert.Equal(StatusCodes.Status401Unauthorized, httpContext.Response.StatusCode);
        Assert.Empty(auditLog.Entries);
    }

    private sealed record AuditEntry(
        string Action,
        string ResourceType,
        string? UserId,
        string? IpAddress,
        string? UserAgent,
        string? AdditionalContext,
        string? ResourceId);

    private sealed class RecordingAuditLogService : IAuditLogService
    {
        public List<AuditEntry> Entries { get; } = [];

        public Task LogAsync(
            string action,
            string resourceType,
            string? userId,
            string? ipAddress,
            string? userAgent,
            string? additionalContext = null,
            string? resourceId = null)
        {
            Entries.Add(new AuditEntry(action, resourceType, userId, ipAddress, userAgent, additionalContext, resourceId));
            return Task.CompletedTask;
        }
    }

    private sealed class StubAuthenticationService : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            => Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
            => Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            => Task.CompletedTask;
    }
}