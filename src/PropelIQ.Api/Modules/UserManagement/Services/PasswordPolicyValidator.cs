using Microsoft.AspNetCore.Identity;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.UserManagement.Services;

/// <summary>
/// Validates password complexity using the same rules configured on
/// <see cref="PasswordOptions"/> in Program.cs so that request-level
/// validation and Identity's own validation stay in sync.
/// </summary>
public sealed class PasswordPolicyValidator
{
    private readonly IPasswordValidator<AppUser> _identityValidator;
    private readonly UserManager<AppUser> _userManager;

    public PasswordPolicyValidator(
        IPasswordValidator<AppUser> identityValidator,
        UserManager<AppUser> userManager)
    {
        _identityValidator = identityValidator;
        _userManager = userManager;
    }

    /// <summary>
    /// Runs the password through all Identity password validators.
    /// Returns a list of error descriptions on failure; empty list on success.
    /// </summary>
    /// <param name="password">Plaintext password from the registration request.</param>
    public async Task<IReadOnlyList<string>> ValidateAsync(string password)
    {
        // Use a transient, un-persisted AppUser as the validation context.
        // Identity validators only inspect the password string — the user object
        // is passed for extensibility hooks (e.g., username-similarity checks).
        var dummy = new AppUser { UserName = "placeholder@validation" };

        var result = await _identityValidator.ValidateAsync(_userManager, dummy, password);

        return result.Succeeded
            ? Array.Empty<string>()
            : result.Errors.Select(e => e.Description).ToList();
    }
}
