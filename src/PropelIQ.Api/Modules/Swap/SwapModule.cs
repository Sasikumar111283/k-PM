using PropelIQ.Api.Modules.Swap.Jobs;
using PropelIQ.Api.Modules.Swap.Services;

namespace PropelIQ.Api.Modules.Swap;

public static class SwapModule
{
    public static IServiceCollection AddSwapModule(this IServiceCollection services)
    {
        services.AddScoped<IStaffAlertService, StaffAlertService>();
        services.AddScoped<IPreferredSlotSwapService, PreferredSlotSwapService>();
        services.AddScoped<IPreferredSlotSwapJob, PreferredSlotSwapJob>();

        return services;
    }
}