using PropelIQ.Api.Modules.AiGovernance.Services;

namespace PropelIQ.Api.Modules.AiGovernance;

public static class AiGovernanceModule
{
    public static IServiceCollection AddAiGovernanceModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ModelVersionPinningOptions>(configuration.GetSection("AiGovernance:ModelPinning"));
        services.Configure<AgreementRateMonitorOptions>(configuration.GetSection("AiGovernance:AgreementRateMonitor"));

        services.AddSingleton<IModelVersionPinningService, ModelVersionPinningService>();
        services.AddSingleton<IAgreementRateSnapshotStore, DistributedAgreementRateSnapshotStore>();
        services.AddSingleton<IAgreementRateMonitorService, AgreementRateMonitorService>();

        services.AddHostedService<ModelVersionPinningStartupValidationHostedService>();
        services.AddHostedService<AgreementRateMonitorHostedService>();

        return services;
    }
}
