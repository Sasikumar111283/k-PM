namespace ClinIQ.Server.Middleware;

/// <summary>
/// Adds security response headers on every response (NFR-003).
/// Registered before authentication middleware so headers are present
/// even on 401/403 responses.
/// Headers applied:
///   - X-Content-Type-Options: nosniff
///   - X-Frame-Options: DENY
///   - Referrer-Policy: strict-origin-when-cross-origin
///   - Permissions-Policy: disables camera, microphone, geolocation
///   - Content-Security-Policy: strict baseline
/// HTTPS redirect and HSTS are configured via built-in ASP.NET Core middleware
/// (app.UseHttpsRedirection / app.UseHsts) in Program.cs.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;

            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            headers["Content-Security-Policy"] =
                "default-src 'self'; " +
                "script-src 'self'; " +
                "style-src 'self' 'unsafe-inline'; " +
                "img-src 'self' data:; " +
                "font-src 'self'; " +
                "connect-src 'self'; " +
                "frame-ancestors 'none'";

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
