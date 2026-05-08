using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record AdminUpdateUserRequest
{
    [Required(ErrorMessage = "Role is required.")]
    [RegularExpression("^(Patient|Staff|Admin)$", ErrorMessage = "Role must be Patient, Staff, or Admin.")]
    public string Role { get; init; } = string.Empty;
}