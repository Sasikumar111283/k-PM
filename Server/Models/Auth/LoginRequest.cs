using System.ComponentModel.DataAnnotations;

namespace ClinIQ.Server.Models.Auth;

/// <summary>
/// Inbound DTO for POST /api/v1/auth/login.
/// Both fields are required; server validates model state before any DB lookup (AC-4).
/// </summary>
public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}
