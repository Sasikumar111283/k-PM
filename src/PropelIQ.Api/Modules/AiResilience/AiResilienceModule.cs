using Microsoft.Extensions.DependencyInjection;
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
        // Register circuit breaker service as singleton so it maintains state across requests
        services.AddSingleton<IAiCircuitBreakerService, AiCircuitBreakerService>();
        
        // Register health probe service
        services.AddScoped<IAiPipelineHealthProbeService, AiPipelineHealthProbeService>();

        return services;
    }
}
