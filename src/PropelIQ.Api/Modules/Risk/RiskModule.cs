using PropelIQ.Api.Modules.Risk.Jobs;
using PropelIQ.Api.Modules.Risk.Services;

namespace PropelIQ.Api.Modules.Risk;

public static class RiskModule
{
    public static IServiceCollection AddRiskModule(this IServiceCollection services)
    {
        services.AddScoped<INoShowRiskRuleEngine, NoShowRiskRuleEngine>();
        services.AddScoped<INoShowRiskScoringJob, NoShowRiskScoringJob>();

        return services;
    }
}
