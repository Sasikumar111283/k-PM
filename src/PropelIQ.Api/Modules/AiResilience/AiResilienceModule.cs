using Microsoft.Extensions.DependencyInjection;
using PropelIQ.Api.Modules.AiResilience.Configuration;
using PropelIQ.Api.Modules.AiResilience.Services;

namespace PropelIQ.Api.Modules.AiResilience;

/// <summary>
/// Extension methods for registering AI resilience (circuit breaker) services.
/// </summary>
public static class AiResilienceModule
{
    /// <summary>
    /// Add AI resilience services to the dependency injection container.
    /// </summary>
    public static IServiceCollection AddAiResilienceModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AiCircuitBreakerOptions>(configuration.GetSection(AiCircuitBreakerOptions.SectionName));

        // Scoped lifetime matches DbContext dependency.
        services.AddScoped<IAiCircuitBreakerService, AiCircuitBreakerService>();
        
        // Register health probe service
        services.AddScoped<IAiPipelineHealthProbeService, AiPipelineHealthProbeService>();

        return services;
    }
}
