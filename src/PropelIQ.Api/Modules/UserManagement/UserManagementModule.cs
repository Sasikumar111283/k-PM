namespace PropelIQ.Api.Modules.UserManagement;

/// <summary>
/// User Management module registration and DI container setup.
/// All User Management internal services are registered here.
/// </summary>
public static class UserManagementModule
{
    /// <summary>
    /// Register all User Management module services into the DI container.
    /// </summary>
    public static IServiceCollection AddUserManagementModule(this IServiceCollection services)
    {
        // Register module services here in subsequent stories
        return services;
    }
}
