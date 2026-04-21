using ClinIQ.Server.Models.Auth;

namespace ClinIQ.Server.Services;

/// <summary>
/// Defines authentication operations: login, token refresh, and logout.
/// All implementations must enforce generic error messages (AC-2) and
/// append-only audit logging for every security event.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Validates credentials and, on success, issues a JWT access token and sets
    /// the rotating HttpOnly refresh cookie.
    /// Returns null when credentials are invalid or the account is deactivated —
    /// callers should return HTTP 401 with a generic message in both cases.
    /// </summary>
    Task<AuthResult> LoginAsync(LoginRequest request, HttpContext httpContext);

    /// <summary>
    /// Rotates the refresh token (reads current from HttpOnly cookie, invalidates it,
    /// issues a new one) and returns a new JWT access token.
    /// Returns null when the cookie is absent, the token is expired, or no matching user exists.
    /// </summary>
    Task<AuthResult> RefreshAsync(HttpContext httpContext);

    /// <summary>
    /// Clears the refresh token cookie, nulls the stored hash, and logs the Logout event.
    /// </summary>
    Task LogoutAsync(HttpContext httpContext);
}

/// <summary>Discriminated result from auth operations.</summary>
public sealed class AuthResult
{
    public LoginResponse? Response { get; init; }
    public string? ErrorMessage { get; init; }
    public bool IsSuccess => Response is not null;

    public static AuthResult Success(LoginResponse response) => new() { Response = response };
    public static AuthResult Failure(string message) => new() { ErrorMessage = message };
}
