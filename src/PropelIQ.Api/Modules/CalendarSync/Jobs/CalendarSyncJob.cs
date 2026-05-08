using PropelIQ.Api.Modules.CalendarSync.Services;

namespace PropelIQ.Api.Modules.CalendarSync.Jobs;

public interface ICalendarSyncJob
{
    Task ExecuteAsync(Guid appointmentId, string trigger, CancellationToken cancellationToken = default);
}

public sealed class CalendarSyncJob : ICalendarSyncJob
{
    private readonly ICalendarSyncService _calendarSyncService;

    public CalendarSyncJob(ICalendarSyncService calendarSyncService)
    {
        _calendarSyncService = calendarSyncService;
    }

    public Task ExecuteAsync(Guid appointmentId, string trigger, CancellationToken cancellationToken = default)
        => _calendarSyncService.ExecuteSyncAsync(appointmentId, trigger, cancellationToken);
}
