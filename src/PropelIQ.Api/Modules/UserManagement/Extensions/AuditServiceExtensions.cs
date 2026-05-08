using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.UserManagement.Extensions;

public static class AuditServiceExtensions
{
    public static IServiceCollection AddAuditService(this IServiceCollection services)
    {
        services.AddScoped<IAuditService, AuditService>();
        return services;
    }
}