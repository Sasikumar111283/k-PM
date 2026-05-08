using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record AdminCreateUserRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "A valid email address is required.")]
    [MaxLength(256, ErrorMessage = "Email must not exceed 256 characters.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "First name is required.")]
    [MaxLength(100, ErrorMessage = "First name must not exceed 100 characters.")]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [MaxLength(100, ErrorMessage = "Last name must not exceed 100 characters.")]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Role is required.")]
    [RegularExpression("^(Patient|Staff)$", ErrorMessage = "Role must be either Patient or Staff.")]
    public string Role { get; init; } = string.Empty;
}