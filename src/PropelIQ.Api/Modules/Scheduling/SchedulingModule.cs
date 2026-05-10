namespace PropelIQ.Api.Modules.Scheduling;

using PropelIQ.Api.Modules.Insurance.Services;
using PropelIQ.Api.Modules.Notifications.Services;
using PropelIQ.Api.Modules.Scheduling.Services;

/// <summary>
/// Scheduling module registration and DI container setup.
/// All Scheduling-internal services are registered here.
/// </summary>
public static class SchedulingModule
{
    /// <summary>
    /// Register all Scheduling module services into the DI container.
    /// </summary>
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services)
    {
        services.AddScoped<ISlotSearchService, SlotSearchService>();
        services.AddScoped<ISlotAvailabilityCacheService, SlotAvailabilityCacheService>();
        services.AddScoped<IAppointmentArrivalService, AppointmentArrivalService>();
        services.AddScoped<IAppointmentDetailService, AppointmentDetailService>();
        services.AddScoped<IAppointmentLifecycleService, AppointmentLifecycleService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IInsurancePreCheckService, InsurancePreCheckService>();
        services.AddScoped<ISlotLifecycleService, SlotLifecycleService>();
        services.AddScoped<INoShowRiskOrchestrator, NoShowRiskOrchestrator>();
        services.AddScoped<IConfirmationDocumentService, ConfirmationDocumentService>();

        return services;
    }
}
