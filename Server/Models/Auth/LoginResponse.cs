namespace ClinIQ.Server.Models.Auth;

/// <summary>
/// Outbound DTO for successful authentication (login and refresh).
/// The refresh token is never included here — it travels only in the
/// HttpOnly cookie (TR-006, NFR-005).
/// </summary>
public sealed class LoginResponse
{
    /// <summary>Short-lived JWT access token (15-min expiry).</summary>
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>Caller's role: Patient | Staff | Admin.</summary>
    public string Role { get; init; } = string.Empty;

    /// <summary>Access token lifetime in seconds (always 900 = 15 min).</summary>
    public int ExpiresIn { get; init; }
}
