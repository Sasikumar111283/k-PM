using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Notifications.Services;

namespace PropelIQ.Api.Modules.Notifications.Jobs;

public interface IHighRiskReminderDispatchJob
{
    Task ExecuteAsync(
        Guid appointmentId,
        NotificationChannel channel,
        int reminderIntervalHours,
        bool isHighRiskExtra,
        string attemptContext,
    string? templateSnapshot,
        CancellationToken cancellationToken = default);
}

public sealed class HighRiskReminderDispatchJob : IHighRiskReminderDispatchJob
{
    private readonly INotificationDispatchService _notificationDispatchService;
    private readonly ILogger<HighRiskReminderDispatchJob> _logger;

    public HighRiskReminderDispatchJob(
        INotificationDispatchService notificationDispatchService,
        ILogger<HighRiskReminderDispatchJob> logger)
    {
        _notificationDispatchService = notificationDispatchService;
        _logger = logger;
    }

    public async Task ExecuteAsync(
        Guid appointmentId,
        NotificationChannel channel,
        int reminderIntervalHours,
        bool isHighRiskExtra,
        string attemptContext,
        string? templateSnapshot,
        CancellationToken cancellationToken = default)
    {
        var result = await _notificationDispatchService.SendAppointmentReminderAsync(
            appointmentId,
            channel,
            reminderIntervalHours,
            isHighRiskExtra,
            attemptContext,
            templateSnapshot,
            cancellationToken);

        _logger.LogInformation(
            "Reminder dispatch completed for appointment {AppointmentId}. Channel={Channel}, IntervalHours={IntervalHours}, HighRiskExtra={IsHighRiskExtra}, Status={Status}, Attempts={Attempts}.",
            appointmentId,
            channel,
            reminderIntervalHours,
            isHighRiskExtra,
            result.Status,
            result.AttemptCount);
    }
}
