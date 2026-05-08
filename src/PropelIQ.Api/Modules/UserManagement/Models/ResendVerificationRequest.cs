using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.UserManagement.Models;

public record ResendVerificationRequest(
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "A valid email address is required.")]
    string Email);

public record ResendVerificationResponse(
    string Message,
    bool VerificationDispatched);
