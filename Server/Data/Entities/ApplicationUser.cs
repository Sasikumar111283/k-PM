using Microsoft.AspNetCore.Identity;

namespace ClinIQ.Server.Data.Entities;

/// <summary>
/// Custom identity user extending ASP.NET Core Identity.
/// Full EF Core mapping and migrations are applied in task_003.
/// Fields used by AuthService: IsActive, Role, RefreshTokenHash,
/// RefreshTokenExpiresAt, LastLoginAt.
/// NOTE: RefreshTokenHash stores a SHA-256 hash — never the raw token.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    /// <summary>When false, login is rejected with a 401 regardless of password validity.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Single role claim value: Patient | Staff | Admin (NFR-005).</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>UTC timestamp of the last successful authentication.</summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// SHA-256 hash of the current refresh token value.
    /// Null when no active refresh token exists (after logout or rotation).
    /// </summary>
    public string? RefreshTokenHash { get; set; }

    /// <summary>UTC expiry of the current refresh token. Checked server-side on every refresh call.</summary>
    public DateTime? RefreshTokenExpiresAt { get; set; }
}
