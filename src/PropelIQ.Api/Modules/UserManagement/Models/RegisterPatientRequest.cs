using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.UserManagement.Models;

/// <summary>
/// Validated payload for POST /api/v1/auth/register (AC-1, AC-5).
/// All string inputs are trimmed at the service layer — model validation only checks
/// structural constraints so that field-level errors can be surfaced to the SPA.
/// </summary>
public record RegisterPatientRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "A valid email address is required.")]
    [MaxLength(256, ErrorMessage = "Email must not exceed 256 characters.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [MaxLength(128, ErrorMessage = "Password must not exceed 128 characters.")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "First name is required.")]
    [MaxLength(100, ErrorMessage = "First name must not exceed 100 characters.")]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [MaxLength(100, ErrorMessage = "Last name must not exceed 100 characters.")]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required.")]
    public DateOnly DateOfBirth { get; init; }

    [Phone(ErrorMessage = "Phone number format is invalid.")]
    [MaxLength(30, ErrorMessage = "Phone number must not exceed 30 characters.")]
    public string? PhoneNumber { get; init; }
}
