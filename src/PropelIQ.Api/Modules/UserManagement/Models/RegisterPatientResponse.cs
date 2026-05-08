namespace PropelIQ.Api.Modules.UserManagement.Models;

/// <summary>
/// Returned on successful registration or pending-account idempotent re-submission (AC-1).
/// Contains only the information needed to render the "Check your email" screen — no tokens
/// or internal identifiers that could be exploited are included in the HTTP response body.
/// </summary>
public record RegisterPatientResponse(
    string UserId,
    string Email,
    string Message,
    DateTime VerificationExpiry);

/// <summary>
/// Returned when the submitted email is already associated with an active, verified account (AC-3).
/// Surfaces a password-reset handoff URL so the SPA can guide the user without creating a
/// duplicate record. The error message is intentionally generic — it must not confirm whether
/// the address is in the system beyond the approved UX contract.
/// </summary>
public record DuplicateEmailResponse(
    string Error,
    string Code,
    string PasswordResetUrl);
