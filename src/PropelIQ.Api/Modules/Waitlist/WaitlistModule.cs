using PropelIQ.Api.Modules.Waitlist.Jobs;
using PropelIQ.Api.Modules.Waitlist.Services;

namespace PropelIQ.Api.Modules.Waitlist;

public static class WaitlistModule
{
    public static IServiceCollection AddWaitlistModule(this IServiceCollection services)
    {
        services.AddScoped<IWaitlistService, WaitlistService>();
        services.AddScoped<IWaitlistAvailabilityJob, WaitlistAvailabilityJob>();

        return services;
    }
}