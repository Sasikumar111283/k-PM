using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;

namespace PropelIQ.Api.Infrastructure.Security;

public sealed class AntiforgeryPolicyOptions
{
    public const string SectionName = "AntiforgeryPolicy";

    public List<string> BypassPathPrefixes { get; set; } =
    [
        "/api/v1/patients/",
    ];

    public string MachineToMachineApiKeyHeaderName { get; set; } = AuthorizationPolicies.MachineToMachineApiKeyHeaderName;

    public bool EnableForUnsafeMethodsOnly { get; set; } = true;

    public string ResponseTokenHeaderName { get; set; } = "X-CSRF-TOKEN";
}

/// <summary>
/// Global anti-forgery enforcement middleware for unsafe methods.
/// Allows strict machine-to-machine bypass only for internal-policy endpoints.
/// </summary>
public sealed class AntiforgeryPolicyMiddleware
{
    private static readonly HashSet<string> UnsafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete,
    };

    private readonly RequestDelegate _next;
    private readonly AntiforgeryPolicyOptions _options;
    private readonly InternalEndpointAuthorizationOptions _internalOptions;
    private readonly ILogger<AntiforgeryPolicyMiddleware> _logger;

    public AntiforgeryPolicyMiddleware(
        RequestDelegate next,
        Microsoft.Extensions.Options.IOptions<AntiforgeryPolicyOptions> options,
        Microsoft.Extensions.Options.IOptions<InternalEndpointAuthorizationOptions> internalOptions,
        ILogger<AntiforgeryPolicyMiddleware> logger)
    {
        _next = next;
        _options = options.Value;
        _internalOptions = internalOptions.Value;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (_options.EnableForUnsafeMethodsOnly && !UnsafeMethods.Contains(context.Request.Method))
        {
            // Expose an up-to-date CSRF token to browser clients on safe requests.
            var tokens = antiforgery.GetAndStoreTokens(context);
            if (!string.IsNullOrWhiteSpace(tokens.RequestToken))
            {
                context.Response.Headers[_options.ResponseTokenHeaderName] = tokens.RequestToken;
            }

            await _next(context);
            return;
        }

        if (ShouldBypass(context))
        {
            await _next(context);
            return;
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context);
            await _next(context);
        }
        catch (AntiforgeryValidationException ex)
        {
            _logger.LogWarning(ex, "CSRF validation failed for {Method} {Path}", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                code = "CSRF_VALIDATION_FAILED",
                error = "Anti-forgery token validation failed.",
            });
        }
    }

    private bool ShouldBypass(HttpContext context)
    {
        // JWT Bearer requests are not CSRF-vulnerable — bypass CSRF for any request with Authorization header
        if (context.Request.Headers.ContainsKey("Authorization"))
        {
            return true;
        }

        var endpoint = context.GetEndpoint();
        if (endpoint is not null)
        {
            // Internal machine-to-machine endpoints bypass CSRF
            var authorizeMetadata = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
            if (authorizeMetadata.Any(a => string.Equals(a.Policy, AuthorizationPolicies.InternalEndpointPolicyName, StringComparison.Ordinal)))
            {
                return true;
            }

            // Public endpoints with no [Authorize] attribute have no session to protect
            if (!authorizeMetadata.Any())
            {
                return true;
            }
        }
        else
        {
            // No endpoint matched — no session context, bypass
            return true;
        }

        foreach (var pathPrefix in _options.BypassPathPrefixes)
        {
            if (context.Request.Path.StartsWithSegments(pathPrefix, StringComparison.OrdinalIgnoreCase)
                && context.Request.Headers.TryGetValue(_options.MachineToMachineApiKeyHeaderName, out var provided)
                && !string.IsNullOrWhiteSpace(_internalOptions.ApiKey)
                && string.Equals(provided.ToString(), _internalOptions.ApiKey, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}

public static class AntiforgeryPolicyExtensions
{
    public static IApplicationBuilder UseAntiforgeryPolicy(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AntiforgeryPolicyMiddleware>();
    }
}
