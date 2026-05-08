using PropelIQ.Api.Modules.Documents.Services;

namespace PropelIQ.Api.Modules.Documents;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services)
    {
        services.AddScoped<IAppointmentPdfService, AppointmentPdfService>();
        return services;
    }
}
