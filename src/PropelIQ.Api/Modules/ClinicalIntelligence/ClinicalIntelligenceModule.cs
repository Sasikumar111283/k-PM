using PropelIQ.Api.Modules.ClinicalIntelligence.Jobs;
using PropelIQ.Api.Modules.ClinicalIntelligence.Queries;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;
using PropelIQ.Api.Infrastructure.Security;

namespace PropelIQ.Api.Modules.ClinicalIntelligence;

/// <summary>
/// Clinical Intelligence module registration and DI container setup.
/// All Clinical Intelligence internal services are registered here.
/// </summary>
public static class ClinicalIntelligenceModule
{
    /// <summary>
    /// Register all Clinical Intelligence module services into the DI container.
    /// </summary>
    public static IServiceCollection AddClinicalIntelligenceModule(this IServiceCollection services, IConfiguration configuration)
    {
        var sidecarBaseUrl = InternalEndpointPolicy.RequireInternalBaseUrl(
            configuration["AiSidecar:BaseUrl"],
            "AiSidecar:BaseUrl");

        services.AddHttpClient("ClinicalSimilaritySidecar", client =>
        {
            client.BaseAddress = sidecarBaseUrl;
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddScoped<IPatientClinicalDataPointService, PatientClinicalDataPointService>();
        services.AddScoped<IClinicalSimilarityClient, ClinicalSimilarityClient>();
        services.AddScoped<IClinicalDeduplicationService, ClinicalDeduplicationService>();
        services.AddScoped<IClinicalSourceReferenceProjectionService, ClinicalSourceReferenceProjectionService>();
        services.AddSingleton<IClinicalConflictLookupService, ClinicalConflictLookupService>();
        services.AddScoped<IClinicalConflictDetectionService, ClinicalConflictDetectionService>();
        services.AddScoped<IClinicalDataAggregationService, ClinicalDataAggregationService>();
        services.AddScoped<IPatient360ProjectionService, Patient360ProjectionService>();
        services.AddScoped<IPatientProfileRefreshService, PatientProfileRefreshService>();
        services.AddScoped<IClinicalDataAggregationJob, ClinicalDataAggregationJob>();
        services.AddScoped<IClinicalConflictDetectionJob, ClinicalConflictDetectionJob>();

        services.AddScoped<IMedicalCodeSuggestionIngestionService, MedicalCodeSuggestionIngestionService>();
        services.AddScoped<ICodeSuggestionCitationProjectionService, CodeSuggestionCitationProjectionService>();
        services.AddScoped<ICodeSuggestionQueryService, CodeSuggestionQueryService>();
        services.AddScoped<IMedicalCodeSuggestionReviewService, MedicalCodeSuggestionReviewService>();
        services.AddScoped<IAgreementRateService, AgreementRateService>();
        services.AddScoped<GetAgreementRateDashboardQueryHandler>();
        services.AddScoped<IAgreementRateAggregationService, AgreementRateAggregationService>();

        return services;
    }
}
