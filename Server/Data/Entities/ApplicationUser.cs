using Microsoft.AspNetCore.Identity;

namespace ClinIQ.Server.Data.Entities;

/// <summary>
/// Custom ASP.NET Core Identity user for ClinIQ.
/// Extends <see cref="IdentityUser"/> (string PK) with HIPAA-aligned fields.
///
/// Security invariants (DR-004, NFR-005, TR-006):
///   - <see cref="RefreshTokenHash"/> stores a hex-encoded SHA-256 hash only.
///     The raw token value is transmitted solely in the HttpOnly cookie.
///   - <see cref="Role"/> holds the single RBAC role: Patient | Staff | Admin.
///     Mutually exclusive — no user holds more than one role.
///   - <see cref="IsActive"/> gates every login attempt; false → HTTP 401.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    /// <summary>
    /// When false, login is rejected with a 401 regardless of password validity.
    /// Defaults to true on creation.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Single RBAC role claim: Patient | Staff | Admin (NFR-005).
    /// Stored as a plain string column; the Identity role tables are also
    /// populated by <see cref="Data.Seeds.RoleSeedMigration"/> for policy-based auth.
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>UTC timestamp of the last successful authentication event.</summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Hex-encoded SHA-256 hash of the active refresh token.
    /// Null when no active refresh token exists (post-logout or after rotation).
    /// The raw value is never persisted — it travels only in the HttpOnly cookie.
    /// </summary>
    public string? RefreshTokenHash { get; set; }

    /// <summary>
    /// UTC expiry of the current refresh token.
    /// AuthService validates this before issuing a new access token (TR-006).
    /// </summary>
    public DateTime? RefreshTokenExpiresAt { get; set; }

    // Navigation property — 1:1 to PatientProfile (null for Staff and Admin users).
    public PatientProfile? PatientProfile { get; set; }
}
