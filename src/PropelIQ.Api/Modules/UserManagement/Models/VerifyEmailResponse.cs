namespace PropelIQ.Api.Modules.UserManagement.Models;

/// <summary>
/// Stable response contract for email-verification outcomes used by SCR-002.
/// </summary>
public record VerifyEmailResponse(
    string Status,
    string Code,
    string Message,
    string? RedirectUrl,
    bool CanResendVerification);

public static class VerifyEmailStatuses
{
    public const string Activated = "Activated";
    public const string AlreadyVerified = "AlreadyVerified";
    public const string LinkExpired = "LinkExpired";
}
