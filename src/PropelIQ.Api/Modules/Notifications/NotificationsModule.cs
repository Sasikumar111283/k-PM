namespace PropelIQ.Api.Modules.Notifications;

/// <summary>
/// Notifications module registration and DI container setup.
/// All Notifications internal services are registered here.
/// </summary>
public static class NotificationsModule
{
    /// <summary>
    /// Register all Notifications module services into the DI container.
    /// </summary>
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        // Register module services here in subsequent stories
        return services;
    }
}
