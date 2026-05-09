using PropelIQ.Api.Modules.WalkIn.Queries;
using PropelIQ.Api.Modules.WalkIn.Services;

namespace PropelIQ.Api.Modules.WalkIn;

public static class WalkInModule
{
    public static IServiceCollection AddWalkInModule(this IServiceCollection services)
    {
        services.AddScoped<IWalkInBookingService, WalkInBookingService>();
        services.AddScoped<ISearchWalkInPatientMatchesQuery, SearchWalkInPatientMatchesQuery>();
        return services;
    }
}
