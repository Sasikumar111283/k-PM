namespace PropelIQ.Api.Modules.ClinicalIntelligence;

/// <summary>
/// Clinical Intelligence module registration and DI container setup.
/// All Clinical Intelligence internal services are registered here.
/// </summary>
public static class ClinicalIntelligenceModule
{
    /// <summary>
    /// Register all Clinical Intelligence module services into the DI container.
    /// </summary>
    public static IServiceCollection AddClinicalIntelligenceModule(this IServiceCollection services)
    {
        // Register module services here in subsequent stories
        return services;
    }
}
