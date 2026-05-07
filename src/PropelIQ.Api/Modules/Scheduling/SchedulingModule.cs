namespace PropelIQ.Api.Modules.Scheduling;

/// <summary>
/// Scheduling module registration and DI container setup.
/// All Scheduling-internal services are registered here.
/// </summary>
public static class SchedulingModule
{
    /// <summary>
    /// Register all Scheduling module services into the DI container.
    /// </summary>
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
    {
        // Register module services here in subsequent stories
        return services;
    }
}
