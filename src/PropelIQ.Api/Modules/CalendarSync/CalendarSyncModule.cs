using PropelIQ.Api.Modules.CalendarSync.Jobs;
using PropelIQ.Api.Modules.CalendarSync.Services;

namespace PropelIQ.Api.Modules.CalendarSync;

public static class CalendarSyncModule
{
    public static IServiceCollection AddCalendarSyncModule(this IServiceCollection services)
    {
        services.AddScoped<ICalendarAuthStateService, CalendarAuthStateService>();
        services.AddScoped<ICalendarSyncService, CalendarSyncService>();
        services.AddScoped<ICalendarSyncJob, CalendarSyncJob>();

        return services;
    }
}
