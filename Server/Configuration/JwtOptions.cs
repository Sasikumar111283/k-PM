namespace ClinIQ.Server.Configuration;

/// <summary>
/// Strongly-typed JWT options bound from environment variables at startup.
/// The Secret is intentionally excluded from appsettings.json — it MUST
/// be supplied via the JWT_SECRET environment variable (min 32 bytes).
/// TR-006: 15-min access token, 7-day rotating refresh token.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// Signing secret loaded from the JWT_SECRET environment variable.
    /// Never persisted to appsettings files or source control.
    /// </summary>
    public string Secret { get; init; } = string.Empty;

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    /// <summary>Defaults to 15 minutes per TR-006 / NFR-006.</summary>
    public int AccessTokenExpiryMinutes { get; init; } = 15;

    /// <summary>Defaults to 7 days for the rotating HttpOnly refresh cookie.</summary>
    public int RefreshTokenExpiryDays { get; init; } = 7;
}
