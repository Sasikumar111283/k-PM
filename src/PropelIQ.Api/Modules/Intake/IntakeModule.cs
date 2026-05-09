using PropelIQ.Api.Modules.Intake.Services;
using PropelIQ.Api.Infrastructure.Security;

namespace PropelIQ.Api.Modules.Intake;

/// <summary>
/// Intake module DI registration.
/// Registers services required for confirmation-first conversational intake (EP-005/us_030)
/// and manual intake as fallback (EP-005/us_031).
/// </summary>
public static class IntakeModule
{
    /// <summary>Register all Intake module services into the DI container.</summary>
    public static IServiceCollection AddIntakeModule(this IServiceCollection services, IConfiguration configuration)
    {
        var sidecarBaseUrl = InternalEndpointPolicy.RequireInternalBaseUrl(
            configuration["AiSidecar:BaseUrl"],
            "AiSidecar:BaseUrl");

        services.AddHttpClient("AiSidecar", client =>
        {
            client.BaseAddress = sidecarBaseUrl;
            client.Timeout = TimeSpan.FromSeconds(15); // sidecar SLO is 10s; 15s is the network+buffer ceiling
        });

        services.AddScoped<IAiSidecarClient, AiSidecarClient>();
        services.AddScoped<IIntakeRecordService, IntakeRecordService>();
        services.AddScoped<IConversationalIntakeService, ConversationalIntakeService>();
        services.AddScoped<IManualIntakeService, ManualIntakeService>();
        services.AddScoped<IIntakeModeTransitionService, IntakeModeTransitionService>();
        services.AddScoped<IIntakeEditService, IntakeEditService>();

        return services;
    }
}
