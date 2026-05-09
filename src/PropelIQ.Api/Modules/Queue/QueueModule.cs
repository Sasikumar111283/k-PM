using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.Queue.Queries;
using PropelIQ.Api.Modules.Queue.Services;

namespace PropelIQ.Api.Modules.Queue;

public static class QueueModule
{
    public static IServiceCollection AddQueueModule(this IServiceCollection services)
    {
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IGetSameDayQueueQuery, GetSameDayQueueQuery>();
        services.AddScoped<ISameDayQueueService, SameDayQueueService>();
        services.AddScoped<IQueueReorderingService, QueueReorderingService>();
        services.AddScoped<IQueueRemovalService, QueueRemovalService>();
        return services;
    }
}
