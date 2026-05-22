using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public interface IProfileService
{
    Task<ProfileViewResponse?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<ProfileUpdateResult> UpdateAsync(
        string userId,
        ProfileUpdateRequest request,
        string? sourceIp,
        string actorRole,
        CancellationToken cancellationToken = default);
}

public sealed class ProfileService : IProfileService
{
    private const string InsuranceProviderClaimType = "profile:insurance_provider";
    private const string InsuranceMemberIdClaimType = "profile:insurance_member_id";

    private readonly UserManager<AppUser> _userManager;
    private readonly IEncryptionService _encryptionService;
    private readonly IAuditService _auditService;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(
        UserManager<AppUser> userManager,
        IEncryptionService encryptionService,
        IAuditService auditService,
        ILogger<ProfileService> logger)
    {
        _userManager = userManager;
        _encryptionService = encryptionService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<ProfileViewResponse?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var claims = await _userManager.GetClaimsAsync(user);
        return MapToView(user, claims);
    }

    public async Task<ProfileUpdateResult> UpdateAsync(
        string userId,
        ProfileUpdateRequest request,
        string? sourceIp,
        string actorRole,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return new ProfileUpdateResult(
                ProfileUpdateStatus.NotFound,
                new ProfileUpdateResponse(false, "Profile not found."));
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var phoneNumber = NormalizeOptional(request.PhoneNumber);
        var biologicalSex = NormalizeOptional(request.BiologicalSex);
        var insuranceProviderName = NormalizeOptional(request.InsuranceProviderName);
            var address = NormalizeOptional(request.Address);
        var insuranceMemberId = NormalizeOptional(request.InsuranceMemberId);

        var normalizedEmail = _userManager.NormalizeEmail(email);
        var duplicateEmailExists = await _userManager.Users.AnyAsync(
            u => u.Id != user.Id && u.NormalizedEmail == normalizedEmail,
            cancellationToken);

        if (duplicateEmailExists)
        {
            return new ProfileUpdateResult(
                ProfileUpdateStatus.ValidationFailed,
                new ProfileUpdateResponse(
                    false,
                    "Validation failed.",
                    Errors: new Dictionary<string, string[]>
                    {
                        ["Email"] = ["Email already in use."]
                    }));
        }

        user.Email = email;
        user.UserName = email;
        user.FirstName = firstName;
        user.LastName = lastName;
        user.DateOfBirth = request.DateOfBirth;
        user.BiologicalSex = biologicalSex;
        user.Address = address;
        user.PhoneNumber = phoneNumber;
        user.EmailRemindersEnabled = request.EmailRemindersEnabled;
        user.SmsRemindersEnabled = request.SmsRemindersEnabled;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = updateResult.Errors
                .GroupBy(e => MapIdentityErrorCodeToField(e.Code), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).Distinct().ToArray(), StringComparer.Ordinal);

            return new ProfileUpdateResult(
                ProfileUpdateStatus.ValidationFailed,
                new ProfileUpdateResponse(false, "Validation failed.", Errors: errors));
        }

        var claimsResult = await SetInsuranceClaimsAsync(user, insuranceProviderName, insuranceMemberId);
        if (!claimsResult.Succeeded)
        {
            var errors = claimsResult.Errors
                .Select(e => e.Description)
                .Distinct()
                .ToArray();

            return new ProfileUpdateResult(
                ProfileUpdateStatus.ValidationFailed,
                new ProfileUpdateResponse(
                    false,
                    "Validation failed.",
                    Errors: new Dictionary<string, string[]>
                    {
                        ["Insurance"] = errors.Length > 0 ? errors : ["Unable to update insurance details."]
                    }));
        }

        await WriteAuditSafeAsync(user.Id, actorRole, sourceIp, cancellationToken);

        var claims = await _userManager.GetClaimsAsync(user);
        return new ProfileUpdateResult(
            ProfileUpdateStatus.Success,
            new ProfileUpdateResponse(
                true,
                "Profile updated successfully.",
                Profile: MapToView(user, claims)));
    }

    private async Task<IdentityResult> SetInsuranceClaimsAsync(
        AppUser user,
        string? insuranceProviderName,
        string? insuranceMemberId)
    {
        var existingClaims = await _userManager.GetClaimsAsync(user);

        var removeResults = new List<IdentityResult>();
        foreach (var claim in existingClaims.Where(c =>
                     c.Type == InsuranceProviderClaimType || c.Type == InsuranceMemberIdClaimType))
        {
            removeResults.Add(await _userManager.RemoveClaimAsync(user, claim));
        }

        var removeError = removeResults.FirstOrDefault(r => !r.Succeeded);
        if (removeError is not null)
        {
            return removeError;
        }

        var addResults = new List<IdentityResult>();

        if (!string.IsNullOrWhiteSpace(insuranceProviderName))
        {
            var encryptedProvider = _encryptionService.Encrypt(insuranceProviderName);
            addResults.Add(await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim(InsuranceProviderClaimType, encryptedProvider)));
        }

        if (!string.IsNullOrWhiteSpace(insuranceMemberId))
        {
            var encryptedMemberId = _encryptionService.Encrypt(insuranceMemberId);
            addResults.Add(await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim(InsuranceMemberIdClaimType, encryptedMemberId)));
        }

        var addError = addResults.FirstOrDefault(r => !r.Succeeded);
        return addError ?? IdentityResult.Success;
    }

    private async Task WriteAuditSafeAsync(
        string userId,
        string actorRole,
        string? sourceIp,
        CancellationToken cancellationToken)
    {
        try
        {
            await _auditService.LogAsync(
                new AuditLogRequest(
                    ActorUserId: userId,
                    ActorRole: actorRole,
                    Action: AuditAction.Update,
                    EntityType: "User",
                    EntityId: userId,
                    SourceIPAddress: string.IsNullOrWhiteSpace(sourceIp) ? "unknown" : sourceIp,
                    AdditionalContext: "PATIENT_PROFILE_UPDATED"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit logging failed for patient profile update on userId {UserId}.", userId);
        }
    }

    private ProfileViewResponse MapToView(AppUser user, IEnumerable<System.Security.Claims.Claim> claims)
    {
        var encryptedProvider = claims.FirstOrDefault(c => c.Type == InsuranceProviderClaimType)?.Value;
        var encryptedMemberId = claims.FirstOrDefault(c => c.Type == InsuranceMemberIdClaimType)?.Value;

        return new ProfileViewResponse(
            Email: user.Email ?? string.Empty,
            FirstName: user.FirstName,
            LastName: user.LastName,
            DateOfBirth: user.DateOfBirth,
            BiologicalSex: user.BiologicalSex,
            Address: user.Address,
            PhoneNumber: user.PhoneNumber,
            InsuranceProviderName: DecryptOrNull(encryptedProvider),
            InsuranceMemberId: DecryptOrNull(encryptedMemberId),
            EmailRemindersEnabled: user.EmailRemindersEnabled,
            SmsRemindersEnabled: user.SmsRemindersEnabled);
    }

    private string? DecryptOrNull(string? encryptedValue)
    {
        if (string.IsNullOrWhiteSpace(encryptedValue))
        {
            return null;
        }

        try
        {
            return _encryptionService.Decrypt(encryptedValue);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to decrypt profile insurance claim value.");
            return null;
        }
    }

    private static string NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string MapIdentityErrorCodeToField(string code)
    {
        return code switch
        {
            "DuplicateEmail" => "Email",
            "DuplicateUserName" => "Email",
            "InvalidEmail" => "Email",
            "InvalidUserName" => "Email",
            _ => "General"
        };
    }
}
