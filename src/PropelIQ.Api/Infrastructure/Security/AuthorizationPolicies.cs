using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Infrastructure.Security;

public static class AuthorizationPolicies
{
    public const string InternalEndpointPolicyName = "InternalEndpoint";
    public const string PatientResourceAccessPolicyName = "PatientResourceAccess";
    public const string MachineToMachineApiKeyHeaderName = "X-Internal-Api-Key";

    public static IServiceCollection AddPropelIQAuthorization(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, LockoutResponseHandler>();
        services.AddScoped<IAuthorizationHandler, InternalEndpointAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, ServerSideRoleAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, ResourceAccessHandler>();

        services.AddAuthorization(options =>
        {
            // In production: fail-closed — every unattributed endpoint requires authentication + server-side role verification.
            // In development: no FallbackPolicy so Swagger UI and [AllowAnonymous] endpoints are accessible.
            // All sensitive controllers carry explicit [Authorize] attributes and remain protected in all environments.
            if (!environment.IsDevelopment())
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new ServerSideRoleRequirement())
                    .Build();
            }

            options.AddPolicy(InternalEndpointPolicyName, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new InternalEndpointRequirement());
            });

            options.AddPolicy(PatientResourceAccessPolicyName, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new ResourceOwnerOrPrivilegedRequirement());
            });
        });

        services.Configure<InternalEndpointAuthorizationOptions>(
            configuration.GetSection(InternalEndpointAuthorizationOptions.SectionName));

        return services;
    }
}

public sealed class InternalEndpointAuthorizationOptions
{
    public const string SectionName = "InternalEndpointAuthorization";

    public string ApiKey { get; set; } = string.Empty;
}

public sealed class InternalEndpointRequirement : IAuthorizationRequirement;

public sealed class ServerSideRoleRequirement : IAuthorizationRequirement;

public sealed class ResourceOwnerOrPrivilegedRequirement : IAuthorizationRequirement;

public sealed class InternalEndpointAuthorizationHandler
    : AuthorizationHandler<InternalEndpointRequirement>
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly InternalEndpointAuthorizationOptions _options;

    public InternalEndpointAuthorizationHandler(
        IHttpContextAccessor httpContextAccessor,
        Microsoft.Extensions.Options.IOptions<InternalEndpointAuthorizationOptions> options)
    {
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        InternalEndpointRequirement requirement)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            context.Fail();
            return Task.CompletedTask;
        }

        // Strict allowlist: internal API key must match configured value.
        if (!string.IsNullOrWhiteSpace(_options.ApiKey)
            && httpContext.Request.Headers.TryGetValue(AuthorizationPolicies.MachineToMachineApiKeyHeaderName, out var provided)
            && string.Equals(provided.ToString(), _options.ApiKey, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        context.Fail();
        return Task.CompletedTask;
    }
}

public sealed class ServerSideRoleAuthorizationHandler
    : AuthorizationHandler<ServerSideRoleRequirement>
{
    private static readonly HashSet<string> KnownRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Patient",
        "Staff",
        "Admin",
    };

    private readonly UserManager<AppUser> _userManager;

    public ServerSideRoleAuthorizationHandler(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ServerSideRoleRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            context.Fail();
            return;
        }

        var appUser = await _userManager.FindByIdAsync(userId);
        if (appUser is null || !appUser.IsActive)
        {
            context.Fail();
            return;
        }

        var dbRoles = await _userManager.GetRolesAsync(appUser);
        if (dbRoles.Count == 0)
        {
            context.Fail();
            return;
        }

        var claimRole = context.User.FindFirstValue(ClaimTypes.Role);
        if (!string.IsNullOrWhiteSpace(claimRole)
            && KnownRoles.Contains(claimRole)
            && dbRoles.Any(role => string.Equals(role, claimRole, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
            return;
        }

        context.Fail();
    }
}
