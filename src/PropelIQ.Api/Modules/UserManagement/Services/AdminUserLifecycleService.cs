using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Modules.Notifications.Adapters;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public enum AdminLifecycleStatus
{
    Success,
    NotFound,
    Conflict,
    ValidationFailed,
    Error,
}

public sealed record AdminLifecycleResult(AdminLifecycleStatus Status, string Code, string Message);

public sealed record AdminCreateUserResult(
    AdminLifecycleStatus Status,
    string Code,
    string Message,
    string? UserId,
    bool InvitationDispatched);

public interface IAdminUserLifecycleService
{
    Task<AdminCreateUserResult> CreateUserAsync(
        AdminCreateUserRequest request,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken = default);

    Task<AdminLifecycleResult> UpdateUserRoleAsync(
        string targetUserId,
        AdminUpdateUserRequest request,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken = default);

    Task<AdminLifecycleResult> DeactivateUserAsync(
        string targetUserId,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminUserListItemResponse>> SearchUsersAsync(
        string? query,
        CancellationToken cancellationToken = default);
}

public sealed class AdminUserLifecycleService : IAdminUserLifecycleService
{
    private static readonly string[] KnownRoles = ["Patient", "Staff", "Admin"];

    private readonly UserManager<AppUser> _userManager;
    private readonly IEmailAdapter _emailAdapter;
    private readonly IAuditService _auditService;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminUserLifecycleService> _logger;

    public AdminUserLifecycleService(
        UserManager<AppUser> userManager,
        IEmailAdapter emailAdapter,
        IAuditService auditService,
        ITokenRevocationService tokenRevocationService,
        IConfiguration configuration,
        ILogger<AdminUserLifecycleService> logger)
    {
        _userManager = userManager;
        _emailAdapter = emailAdapter;
        _auditService = auditService;
        _tokenRevocationService = tokenRevocationService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AdminCreateUserResult> CreateUserAsync(
        AdminCreateUserRequest request,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken = default)
    {
        var role = request.Role.Trim();
        if (!string.Equals(role, "Patient", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(role, "Staff", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminCreateUserResult(
                AdminLifecycleStatus.ValidationFailed,
                "INVALID_ROLE",
                "Role must be either Patient or Staff.",
                null,
                false);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null && existing.IsActive)
        {
            return new AdminCreateUserResult(
                AdminLifecycleStatus.Conflict,
                "EMAIL_ALREADY_REGISTERED",
                "An account with this email already exists.",
                null,
                false);
        }

        if (existing is not null && !existing.IsActive)
        {
            return await ReactivateDeactivatedUserAsync(existing, request, actorUserId, actorRole, sourceIp, cancellationToken);
        }

        var newUser = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = ParseRole(role),
            IsActive = true,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
        };

        var temporaryPassword = string.IsNullOrWhiteSpace(request.Password)
            ? GenerateTemporaryPassword()
            : request.Password;
        var createResult = await _userManager.CreateAsync(newUser, temporaryPassword);
        if (!createResult.Succeeded)
        {
            _logger.LogWarning(
                "Admin account creation failed for {Email}. Errors: {Errors}",
                email,
                string.Join("; ", createResult.Errors.Select(error => error.Description)));

            return new AdminCreateUserResult(
                AdminLifecycleStatus.ValidationFailed,
                "ACCOUNT_CREATE_FAILED",
                "Unable to create account.",
                null,
                false);
        }

        var normalizedRole = NormalizeRole(role);
        var roleResult = await _userManager.AddToRoleAsync(newUser, normalizedRole);
        if (!roleResult.Succeeded)
        {
            _logger.LogError(
                "Role assignment failed for user {UserId}. Errors: {Errors}",
                newUser.Id,
                string.Join("; ", roleResult.Errors.Select(error => error.Description)));

            await _userManager.DeleteAsync(newUser);

            return new AdminCreateUserResult(
                AdminLifecycleStatus.Error,
                "ROLE_ASSIGNMENT_FAILED",
                "Unable to create account role assignment.",
                null,
                false);
        }

        var invitationDispatched = await TrySendInvitationAsync(newUser, cancellationToken);

        await WriteAuditSafeAsync(
            actorUserId,
            actorRole,
            AuditAction.Create,
            "AppUser",
            newUser.Id,
            sourceIp,
            $"USER_CREATED;ROLE={normalizedRole};INVITATION_DISPATCHED={invitationDispatched}",
            cancellationToken);

        return new AdminCreateUserResult(
            AdminLifecycleStatus.Success,
            "USER_CREATED",
            invitationDispatched
                ? "User account created and invitation dispatched."
                : "User account created but invitation dispatch failed.",
            newUser.Id,
            invitationDispatched);
    }

    public async Task<AdminLifecycleResult> UpdateUserRoleAsync(
        string targetUserId,
        AdminUpdateUserRequest request,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(candidate => candidate.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.NotFound, "USER_NOT_FOUND", "User not found.");
        }

        var role = request.Role.Trim();
        if (!KnownRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.ValidationFailed, "INVALID_ROLE", "Role must be Patient, Staff, or Admin.");
        }

        var normalizedRole = NormalizeRole(role);
        var currentRoles = await _userManager.GetRolesAsync(user);
        var currentRole = currentRoles.FirstOrDefault(existingRole => KnownRoles.Contains(existingRole, StringComparer.OrdinalIgnoreCase));

        if (string.Equals(currentRole, normalizedRole, StringComparison.OrdinalIgnoreCase))
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.Success, "ROLE_UNCHANGED", "User role is already set to the requested role.");
        }

        var rolesToRemove = currentRoles.Where(existingRole => KnownRoles.Contains(existingRole, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                return new AdminLifecycleResult(AdminLifecycleStatus.Error, "ROLE_REMOVE_FAILED", "Unable to update user role.");
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, normalizedRole);
        if (!addResult.Succeeded)
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.Error, "ROLE_ADD_FAILED", "Unable to update user role.");
        }

        user.Role = ParseRole(normalizedRole);
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.Error, "USER_UPDATE_FAILED", "Unable to persist role update.");
        }

        await _tokenRevocationService.RevokeUserSessionsAsync(user.Id, "ROLE_CHANGED", cancellationToken);

        await WriteAuditSafeAsync(
            actorUserId,
            actorRole,
            AuditAction.Update,
            "AppUser",
            user.Id,
            sourceIp,
            $"ROLE_UPDATED;FROM={currentRole ?? "None"};TO={normalizedRole}",
            cancellationToken);

        return new AdminLifecycleResult(AdminLifecycleStatus.Success, "ROLE_UPDATED", "User role updated successfully.");
    }

    public async Task<AdminLifecycleResult> DeactivateUserAsync(
        string targetUserId,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken = default)
    {
        if (string.Equals(targetUserId, actorUserId, StringComparison.Ordinal))
        {
            return new AdminLifecycleResult(
                AdminLifecycleStatus.Conflict,
                "SELF_DEACTIVATION_FORBIDDEN",
                "Cannot deactivate your own account.");
        }

        var user = await _userManager.Users.FirstOrDefaultAsync(candidate => candidate.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.NotFound, "USER_NOT_FOUND", "User not found.");
        }

        if (!user.IsActive)
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.Success, "USER_ALREADY_DEACTIVATED", "User account is already deactivated.");
        }

        user.IsActive = false;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminLifecycleResult(AdminLifecycleStatus.Error, "USER_DEACTIVATION_FAILED", "Unable to deactivate user account.");
        }

        await _tokenRevocationService.RevokeUserSessionsAsync(user.Id, "ACCOUNT_DEACTIVATED", cancellationToken);

        await WriteAuditSafeAsync(
            actorUserId,
            actorRole,
            AuditAction.Deactivate,
            "AppUser",
            user.Id,
            sourceIp,
            "USER_DEACTIVATED",
            cancellationToken);

        return new AdminLifecycleResult(AdminLifecycleStatus.Success, "USER_DEACTIVATED", "User account deactivated successfully.");
    }

    public async Task<IReadOnlyList<AdminUserListItemResponse>> SearchUsersAsync(
        string? query,
        CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(candidate => candidate.Email)
            .Take(500)
            .ToListAsync(cancellationToken);

        var items = users.Select(user => new AdminUserListItemResponse(
            UserId: user.Id,
                Name: BuildDisplayName(user.FirstName, user.LastName),
                Email: user.Email ?? string.Empty,
                Role: user.Role.ToString(),
                IsActive: user.IsActive))
            .ToList();

        if (string.IsNullOrWhiteSpace(query))
        {
            return items;
        }

        var filter = query.Trim();
        return items
            .Where(item =>
                item.Email.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async Task<AdminCreateUserResult> ReactivateDeactivatedUserAsync(
        AppUser user,
        AdminCreateUserRequest request,
        string actorUserId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken)
    {
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.IsActive = true;
        user.EmailConfirmed = false;

        var normalizedRole = NormalizeRole(request.Role.Trim());
        user.Role = ParseRole(normalizedRole);

        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToRemove = currentRoles.Where(r => KnownRoles.Contains(r, StringComparer.OrdinalIgnoreCase)).ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeRoleResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeRoleResult.Succeeded)
            {
                _logger.LogWarning(
                    "Role removal failed during reactivation for user {UserId}. Errors: {Errors}",
                    user.Id,
                    string.Join("; ", removeRoleResult.Errors.Select(e => e.Description)));
            }
        }

        var addRoleResult = await _userManager.AddToRoleAsync(user, normalizedRole);
        if (!addRoleResult.Succeeded)
        {
            _logger.LogWarning(
                "Role assignment failed during reactivation for user {UserId}. Errors: {Errors}",
                user.Id,
                string.Join("; ", addRoleResult.Errors.Select(e => e.Description)));
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            await _userManager.RemovePasswordAsync(user);
            await _userManager.AddPasswordAsync(user, request.Password);
        }
        else
        {
            var tempPassword = GenerateTemporaryPassword();
            await _userManager.RemovePasswordAsync(user);
            await _userManager.AddPasswordAsync(user, tempPassword);
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            _logger.LogWarning(
                "Reactivation update failed for user {UserId}. Errors: {Errors}",
                user.Id,
                string.Join("; ", updateResult.Errors.Select(e => e.Description)));

            return new AdminCreateUserResult(
                AdminLifecycleStatus.Error,
                "REACTIVATION_FAILED",
                "Unable to reactivate user account.",
                null,
                false);
        }

        var invitationDispatched = await TrySendInvitationAsync(user, cancellationToken);

        await WriteAuditSafeAsync(
            actorUserId,
            actorRole,
            AuditAction.Update,
            "AppUser",
            user.Id,
            sourceIp,
            $"USER_REACTIVATED;ROLE={normalizedRole};INVITATION_DISPATCHED={invitationDispatched}",
            cancellationToken);

        return new AdminCreateUserResult(
            AdminLifecycleStatus.Success,
            "USER_REACTIVATED",
            invitationDispatched
                ? "User account reactivated and invitation dispatched."
                : "User account reactivated but invitation dispatch failed.",
            user.Id,
            invitationDispatched);
    }

    private async Task<bool> TrySendInvitationAsync(AppUser user, CancellationToken cancellationToken)
    {
        try
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = Uri.EscapeDataString(token);
            var baseUrl = _configuration["Registration:BaseUrl"]?.TrimEnd('/') ?? string.Empty;
            var verificationLink = $"{baseUrl}/verify-email?userId={Uri.EscapeDataString(user.Id)}&token={encodedToken}";

            var htmlBody = $"""
                <html><body style="font-family:Arial,sans-serif;color:#1a1a1a;">
                <p>Hello {System.Net.WebUtility.HtmlEncode(user.FirstName)},</p>
                <p>Your PropelIQ account has been created by an administrator.</p>
                <p>Please verify your email to activate sign-in access:</p>
                <p style="text-align:center;margin:24px 0;">
                  <a href="{System.Net.WebUtility.HtmlEncode(verificationLink)}"
                     style="display:inline-block;padding:12px 28px;background-color:#0F5BE8;color:#ffffff;text-decoration:none;border-radius:6px;font-weight:600;font-size:15px;">
                    Verify account
                  </a>
                </p>
                <p style="font-size:12px;color:#6b7280;">If the button above does not work, copy and paste this link into your browser:<br/>{System.Net.WebUtility.HtmlEncode(verificationLink)}</p>
                </body></html>
                """;

            var invitationResult = await _emailAdapter.SendAsync(
                user.Email ?? string.Empty,
                "Your PropelIQ account invitation",
                htmlBody,
                cancellationToken);

            if (!invitationResult.Success)
            {
                _logger.LogWarning(
                    "Invitation dispatch failed for user {UserId}. Channel={Channel}; Status={Status}; Error={Error}",
                    user.Id,
                    invitationResult.Channel,
                    invitationResult.Status,
                    invitationResult.Error);
            }

            return invitationResult.Success;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Invitation dispatch threw for user {UserId}.", user.Id);
            return false;
        }
    }

    private async Task WriteAuditSafeAsync(
        string actorUserId,
        string actorRole,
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
                    ActorRole: actorRole,
                    Action: action,
                    EntityType: entityType,
                    EntityId: entityId,
                    SourceIPAddress: string.IsNullOrWhiteSpace(sourceIp) ? "unknown" : sourceIp,
                    AdditionalContext: additionalContext),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit logging failed for admin lifecycle action {Action} on {EntityType}/{EntityId}.", action, entityType, entityId);
        }
    }

    private static UserRole ParseRole(string role) => NormalizeRole(role) switch
    {
        "Admin" => UserRole.Admin,
        "Staff" => UserRole.Staff,
        _ => UserRole.Patient,
    };

    private static string NormalizeRole(string role)
    {
        return role.Trim().ToLowerInvariant() switch
        {
            "admin" => "Admin",
            "staff" => "Staff",
            _ => "Patient",
        };
    }

    private static string BuildDisplayName(string firstName, string lastName)
    {
        var joined = string.Join(' ', [firstName?.Trim() ?? string.Empty, lastName?.Trim() ?? string.Empty]).Trim();
        return string.IsNullOrWhiteSpace(joined) ? "Unknown User" : joined;
    }

    private static string GenerateTemporaryPassword()
    {
        const string pool = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%^&*";
        var bytes = RandomNumberGenerator.GetBytes(24);
        var chars = bytes.Select(value => pool[value % pool.Length]).ToArray();

        // Identity policy: >=8 chars, include digit and symbol.
        var password = new string(chars);
        if (!password.Any(char.IsDigit))
        {
            password = password[..^1] + "4";
        }

        if (!password.Any(ch => "!@#$%^&*".Contains(ch)))
        {
            password = password[..^2] + "!" + password[^1];
        }

        return password;
    }
}