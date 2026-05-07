using Microsoft.AspNetCore.Identity;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public static class RoleSeeder
{
    private static readonly string[] SystemRoles = ["Patient", "Staff", "Admin"];

    /// <summary>
    /// Idempotent role seeding — safe to call on every startup.
    /// Roles are static system constants; no dynamic role creation is permitted at runtime (NFR-007).
    /// </summary>
    public static async Task SeedAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        foreach (var role in SystemRoles)
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (result.Succeeded)
                logger.LogInformation("Role '{Role}' created.", role);
            else
                logger.LogError("Failed to create role '{Role}': {Errors}", role,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
