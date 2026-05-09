using PropelIQ.Api.Modules.Documents.Jobs;
using PropelIQ.Api.Modules.Documents.Services;
using PropelIQ.Api.Infrastructure.Security;

namespace PropelIQ.Api.Modules.Documents;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        var sidecarBaseUrl = InternalEndpointPolicy.RequireInternalBaseUrl(
            configuration["AiSidecar:BaseUrl"],
            "AiSidecar:BaseUrl");

        services.AddHttpClient("DocumentAiSidecar", client =>
        {
            client.BaseAddress = sidecarBaseUrl;
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddScoped<IAppointmentPdfService, AppointmentPdfService>();
        services.AddScoped<IClinicalDocumentUploadService, ClinicalDocumentUploadService>();
        services.AddScoped<IClinicalDocumentStorageService, ClinicalDocumentStorageService>();
        services.AddScoped<IClinicalDocumentService, ClinicalDocumentService>();
        services.AddScoped<IClinicalDocumentQueueEstimator, ClinicalDocumentQueueEstimator>();
        services.AddScoped<IClinicalDocumentAiClient, ClinicalDocumentAiClient>();
        services.AddScoped<IClinicalDocumentProcessingService, ClinicalDocumentProcessingService>();
        services.AddScoped<IProcessingSlaMetricsService, ProcessingSlaMetricsService>();
        services.AddScoped<IClinicalDocumentProcessingJob, ClinicalDocumentProcessingJob>();
        return services;
    }
}
