using System.Web;
using Microsoft.AspNetCore.Identity;
using PropelIQ.Api.Modules.Notifications.Adapters;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public enum RegistrationOutcome
{
    Created,
    PendingExists,
    ActiveDuplicate,
    PasswordValidationFailed,
    IdentityError
}

public sealed record RegistrationResult(
    RegistrationOutcome Outcome,
    RegisterPatientResponse? Pending = null,
    DuplicateEmailResponse? Duplicate = null,
    IReadOnlyList<string>? Errors = null);

public interface IPatientRegistrationService
{
    Task<RegistrationResult> RegisterAsync(
        RegisterPatientRequest request,
        CancellationToken cancellationToken = default);

    Task<AppUser?> FindPendingAccountByEmailAsync(string email);

    Task SendVerificationEmailAsync(
        AppUser user,
        string email,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Orchestrates patient account provisioning per UC-001 (AC-1, AC-3, AC-5).
///
/// Behaviour matrix:
///   New email         → create inactive account, assign Patient role, dispatch verification email → Created
///   Email + unverified account (pending) → return existing verification-pending contract → PendingExists
///   Email + verified active account → return duplicate-email contract with password-reset URL → ActiveDuplicate
///
/// Idempotency: double-submit on a pending account reuses the existing user record and
/// re-dispatches the verification email without creating a duplicate.
/// </summary>
public sealed class PatientRegistrationService : IPatientRegistrationService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly PasswordPolicyValidator _passwordPolicyValidator;
    private readonly IEmailAdapter _emailAdapter;
    private readonly IConfiguration _config;
    private readonly ILogger<PatientRegistrationService> _logger;

    public PatientRegistrationService(
        UserManager<AppUser> userManager,
        PasswordPolicyValidator passwordPolicyValidator,
        IEmailAdapter emailAdapter,
        IConfiguration config,
        ILogger<PatientRegistrationService> logger)
    {
        _userManager = userManager;
        _passwordPolicyValidator = passwordPolicyValidator;
        _emailAdapter = emailAdapter;
        _config = config;
        _logger = logger;
    }

    public async Task<RegistrationResult> RegisterAsync(
        RegisterPatientRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        // ------------------------------------------------------------------
        // 1. Password-complexity validation (before touching the DB) — AC-5
        // ------------------------------------------------------------------
        var passwordErrors = await _passwordPolicyValidator.ValidateAsync(request.Password);
        if (passwordErrors.Count > 0)
        {
            _logger.LogDebug("Password validation failed for registration attempt (email hash: {EmailHash}).",
                HashEmail(email));
            return new RegistrationResult(
                RegistrationOutcome.PasswordValidationFailed,
                Errors: passwordErrors);
        }

        // ------------------------------------------------------------------
        // 2. Duplicate-email detection — AC-3 + idempotency edge case
        // ------------------------------------------------------------------
        var existing = await _userManager.FindByEmailAsync(email);

        if (existing is not null)
        {
            if (existing.EmailConfirmed && existing.IsActive)
            {
                // Active verified account → surface duplicate-email contract (AC-3)
                _logger.LogInformation(
                    "Registration attempted for already-active account (userId: {UserId}).",
                    existing.Id);

                var resetUrl = BuildPasswordResetUrl();
                return new RegistrationResult(
                    RegistrationOutcome.ActiveDuplicate,
                    Duplicate: new DuplicateEmailResponse(
                        Error: "An account with this email already exists.",
                        Code: "EMAIL_ALREADY_REGISTERED",
                        PasswordResetUrl: resetUrl));
            }

            // Pending (unverified) account → idempotent re-dispatch
            _logger.LogInformation(
                "Pending account detected for userId: {UserId} — re-dispatching verification email.",
                existing.Id);

            var verificationExpiry = GetVerificationExpiry();
            await SendVerificationEmailAsync(existing, email, cancellationToken);

            return new RegistrationResult(
                RegistrationOutcome.PendingExists,
                Pending: new RegisterPatientResponse(
                    UserId: existing.Id,
                    Email: email,
                    Message: "A verification email has been sent. Please check your inbox.",
                    VerificationExpiry: verificationExpiry));
        }

        // ------------------------------------------------------------------
        // 3. Create new inactive patient account
        // ------------------------------------------------------------------
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            DateOfBirth = request.DateOfBirth,
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = false,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors.Select(e => e.Description).ToList();
            _logger.LogWarning(
                "Identity user creation failed for registration attempt. Errors: {Errors}",
                string.Join("; ", errors));
            return new RegistrationResult(RegistrationOutcome.IdentityError, Errors: errors);
        }

        // Assign the Patient role (idempotent — RoleSeeder ensures role exists at startup)
        var roleResult = await _userManager.AddToRoleAsync(user, "Patient");
        if (!roleResult.Succeeded)
        {
            _logger.LogError(
                "Failed to assign Patient role to new user {UserId}. Errors: {Errors}",
                user.Id,
                string.Join("; ", roleResult.Errors.Select(e => e.Description)));
            // Continue — the account was created; role assignment failure is recoverable
        }

        _logger.LogInformation("New patient account created — userId: {UserId}.", user.Id);

        // ------------------------------------------------------------------
        // 4. Dispatch email verification (delivery failure is non-blocking)
        // ------------------------------------------------------------------
        var expiry = GetVerificationExpiry();
        await SendVerificationEmailAsync(user, email, cancellationToken);

        return new RegistrationResult(
            RegistrationOutcome.Created,
            Pending: new RegisterPatientResponse(
                UserId: user.Id,
                Email: email,
                Message: "Registration successful. Please verify your email to activate your account.",
                VerificationExpiry: expiry));
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    public async Task<AppUser?> FindPendingAccountByEmailAsync(string email)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        return user is { EmailConfirmed: false, IsActive: false } ? user : null;
    }

    public async Task SendVerificationEmailAsync(
        AppUser user,
        string email,
        CancellationToken cancellationToken)
    {
        try
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = HttpUtility.UrlEncode(token);
            var baseUrl = _config["Registration:BaseUrl"]?.TrimEnd('/') ?? string.Empty;
            var verificationUrl =
                $"{baseUrl}/verify-email?userId={HttpUtility.UrlEncode(user.Id)}&token={encodedToken}";

            var expiryHours = _config.GetValue<int>("Registration:VerificationTokenExpiryHours", 24);
            var htmlBody = BuildVerificationEmailBody(user.FirstName, verificationUrl, expiryHours);

            var result = await _emailAdapter.SendAsync(
                email,
                "Verify your PropelIQ account",
                htmlBody,
                cancellationToken);

            if (!result.Success)
            {
                _logger.LogWarning(
                    "Verification email delivery failed for userId: {UserId}. Status: {Status}. Error: {Error}",
                    user.Id, result.Status, result.Error);
            }
            else
            {
                _logger.LogInformation(
                    "Verification email dispatched successfully for userId: {UserId}.",
                    user.Id);
            }
        }
        catch (Exception ex)
        {
            // Email dispatch failure must not fail the registration response — account remains
            // inactive and recoverable through the resend flow.
            _logger.LogError(ex,
                "Unexpected error dispatching verification email for userId: {UserId}.",
                user.Id);
        }
    }

    private string BuildPasswordResetUrl()
    {
        var baseUrl = _config["Registration:BaseUrl"]?.TrimEnd('/') ?? string.Empty;
        return $"{baseUrl}/forgot-password";
    }

    private DateTime GetVerificationExpiry()
    {
        var hours = _config.GetValue<int>("Registration:VerificationTokenExpiryHours", 24);
        return DateTime.UtcNow.AddHours(hours);
    }

    private static string BuildVerificationEmailBody(string firstName, string verificationUrl, int expiryHours) =>
        $"""
        <html><body style="font-family:Arial,sans-serif;color:#1a1a1a;">
        <p>Hi {System.Net.WebUtility.HtmlEncode(firstName)},</p>
        <p>Thank you for registering with PropelIQ. Please verify your email address by clicking the button below:</p>
        <p style="text-align:center;margin:24px 0;">
          <a href="{System.Net.WebUtility.HtmlEncode(verificationUrl)}"
             style="display:inline-block;padding:12px 28px;background-color:#0F5BE8;color:#ffffff;text-decoration:none;border-radius:6px;font-weight:600;font-size:15px;">
            Verify my email
          </a>
        </p>
        <p style="font-size:12px;color:#6b7280;">If the button above does not work, copy and paste this link into your browser:<br/>{System.Net.WebUtility.HtmlEncode(verificationUrl)}</p>
        <p>This link expires in {expiryHours} hour{(expiryHours == 1 ? "" : "s")}.</p>
        <p>If you did not create this account, you can safely ignore this email.</p>
        </body></html>
        """;

    /// <summary>Safe one-way hash of email for structured logging — never log raw PHI.</summary>
    private static string HashEmail(string email)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(email));
        return Convert.ToHexString(bytes)[..12];
    }
}
