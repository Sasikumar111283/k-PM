using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record ProfileUpdateRequest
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

    public DateOnly? DateOfBirth { get; init; }

    [MaxLength(50, ErrorMessage = "Biological sex must not exceed 50 characters.")]
    public string? BiologicalSex { get; init; }

    [MaxLength(500, ErrorMessage = "Address must not exceed 500 characters.")]
    public string? Address { get; init; }

    [Phone(ErrorMessage = "Phone number format is invalid.")]
    [MaxLength(30, ErrorMessage = "Phone number must not exceed 30 characters.")]
    public string? PhoneNumber { get; init; }

    [MaxLength(256, ErrorMessage = "Insurance provider name must not exceed 256 characters.")]
    public string? InsuranceProviderName { get; init; }

    [MaxLength(128, ErrorMessage = "Insurance member ID must not exceed 128 characters.")]
    public string? InsuranceMemberId { get; init; }

    public bool EmailRemindersEnabled { get; init; } = true;

    public bool SmsRemindersEnabled { get; init; }
}
