using Microsoft.AspNetCore.Identity;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public interface IEmailVerificationService
{
    Task<VerifyEmailResponse> VerifyEmailAsync(
        string userId,
        string token,
        string? sourceIp,
        CancellationToken cancellationToken = default);

    Task<ResendVerificationResponse> ResendVerificationAsync(
        ResendVerificationRequest request,
        string? sourceIp,
        CancellationToken cancellationToken = default);
}

public sealed class EmailVerificationService : IEmailVerificationService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IPatientRegistrationService _registrationService;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailVerificationService> _logger;

    public EmailVerificationService(
        UserManager<AppUser> userManager,
        IPatientRegistrationService registrationService,
        IAuditService auditService,
        IConfiguration configuration,
        ILogger<EmailVerificationService> logger)
    {
        _userManager = userManager;
        _registrationService = registrationService;
        _auditService = auditService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<VerifyEmailResponse> VerifyEmailAsync(
        string userId,
        string token,
        string? sourceIp,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            return ExpiredResponse();
        }

        // Deterministic one-time behavior for replayed link clicks.
        if (user.EmailConfirmed)
        {
            if (!user.IsActive)
            {
                user.IsActive = true;
                await _userManager.UpdateAsync(user);
            }

            await EnsurePatientRoleAsync(user);

            return new VerifyEmailResponse(
                Status: VerifyEmailStatuses.AlreadyVerified,
                Code: "ALREADY_VERIFIED",
                Message: "Account already verified. You can sign in.",
                RedirectUrl: GetLoginRedirectUrl(),
                CanResendVerification: false);
        }

        var confirmationResult = await _userManager.ConfirmEmailAsync(user, token);

        if (!confirmationResult.Succeeded)
        {
            _logger.LogInformation(
                "Email verification failed for userId {UserId}. Returning deterministic link-expired response.",
                user.Id);

            return ExpiredResponse();
        }

        user.IsActive = true;
        await _userManager.UpdateAsync(user);
        await EnsurePatientRoleAsync(user);

        await WriteAuditSafeAsync(
            actorUserId: user.Id,
            action: AuditAction.Update,
            entityType: "AppUser",
            entityId: user.Id,
            sourceIp: sourceIp,
            additionalContext: "EMAIL_VERIFIED_ACCOUNT_ACTIVATED",
            cancellationToken: cancellationToken);

        _logger.LogInformation("Account activated via verification link for userId {UserId}.", user.Id);

        return new VerifyEmailResponse(
            Status: VerifyEmailStatuses.Activated,
            Code: "EMAIL_VERIFIED",
            Message: "Account activated successfully. You can now sign in.",
            RedirectUrl: GetLoginRedirectUrl(),
            CanResendVerification: false);
    }

    public async Task<ResendVerificationResponse> ResendVerificationAsync(
        ResendVerificationRequest request,
        string? sourceIp,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var pendingAccount = await _registrationService.FindPendingAccountByEmailAsync(normalizedEmail);

        if (pendingAccount is null)
        {
            _logger.LogInformation(
                "Resend verification requested for a non-pending account (email hash: {EmailHash}).",
                HashEmail(normalizedEmail));

            // Generic response avoids account enumeration.
            return new ResendVerificationResponse(
                Message: "If your account is pending verification, a new verification email has been sent.",
                VerificationDispatched: true);
        }

        await _registrationService.SendVerificationEmailAsync(
            pendingAccount,
            normalizedEmail,
            cancellationToken);

        await WriteAuditSafeAsync(
            actorUserId: pendingAccount.Id,
            action: AuditAction.Update,
            entityType: "AppUser",
            entityId: pendingAccount.Id,
            sourceIp: sourceIp,
            additionalContext: "EMAIL_VERIFICATION_RESENT",
            cancellationToken: cancellationToken);

        _logger.LogInformation("Verification email resent for pending userId {UserId}.", pendingAccount.Id);

        return new ResendVerificationResponse(
            Message: "If your account is pending verification, a new verification email has been sent.",
            VerificationDispatched: true);
    }

    private async Task EnsurePatientRoleAsync(AppUser user)
    {
        if (await _userManager.IsInRoleAsync(user, "Patient"))
        {
            return;
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Patient");
        if (!roleResult.Succeeded)
        {
            _logger.LogWarning(
                "Failed to ensure Patient role during verification for userId {UserId}. Errors: {Errors}",
                user.Id,
                string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }
    }

    private async Task WriteAuditSafeAsync(
        string actorUserId,
        AuditAction action,
        string entityType,
        string entityId,
        string? sourceIp,
        string additionalContext,
        CancellationToken cancellationToken)
    {
        try
        {
            await _auditService.LogAsync(
                new AuditLogRequest(
                    ActorUserId: actorUserId,
                    ActorRole: "Patient",
                    Action: action,
                    EntityType: entityType,
                    EntityId: entityId,
                    SourceIPAddress: string.IsNullOrWhiteSpace(sourceIp) ? "unknown" : sourceIp,
                    AdditionalContext: additionalContext),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Audit logging failed for action {Action} entity {EntityType}/{EntityId}.",
                action,
                entityType,
                entityId);
        }
    }

    private VerifyEmailResponse ExpiredResponse() =>
        new(
            Status: VerifyEmailStatuses.LinkExpired,
            Code: "LINK_EXPIRED_OR_INVALID",
            Message: "Verification link is expired or invalid. Please request a new verification email.",
            RedirectUrl: null,
            CanResendVerification: true);

    private string GetLoginRedirectUrl() =>
        _configuration["Registration:LoginRedirectUrl"]
        ?? $"{(_configuration["Registration:BaseUrl"] ?? string.Empty).TrimEnd('/')}/login?activated=true";

    private static string HashEmail(string email)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(email));
        return Convert.ToHexString(bytes)[..12];
    }
}
