using Hangfire;
using PropelIQ.Api.Modules.Documents.Services;
using PropelIQ.Api.Modules.Notifications.Services;

namespace PropelIQ.Api.Modules.Notifications.Jobs;

public interface IAppointmentConfirmationPdfJob
{
    Task ExecuteAsync(Guid appointmentId, CancellationToken cancellationToken = default);
}

public sealed class AppointmentConfirmationPdfJob : IAppointmentConfirmationPdfJob
{
    private readonly IAppointmentPdfService _appointmentPdfService;
    private readonly INotificationDispatchService _notificationDispatchService;
    private readonly ILogger<AppointmentConfirmationPdfJob> _logger;

    public AppointmentConfirmationPdfJob(
        IAppointmentPdfService appointmentPdfService,
        INotificationDispatchService notificationDispatchService,
        ILogger<AppointmentConfirmationPdfJob> logger)
    {
        _appointmentPdfService = appointmentPdfService;
        _notificationDispatchService = notificationDispatchService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 60, 180, 420 })]
    public async Task ExecuteAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var generateResult = await _appointmentPdfService.GenerateAndStoreAsync(appointmentId, cancellationToken);

        if (!generateResult.Success || generateResult.Payload is null || generateResult.PdfBytes is null)
        {
            throw new InvalidOperationException(
                $"Unable to generate appointment confirmation PDF for appointment {appointmentId}. Error={generateResult.Error ?? "UNKNOWN"}");
        }

        var emailResult = await _notificationDispatchService.SendAppointmentConfirmationEmailAsync(
            appointmentId,
            generateResult.Payload,
            generateResult.PdfBytes,
            cancellationToken);

        if (!emailResult.Success)
        {
            _logger.LogWarning(
                "Appointment confirmation email failed after retries for appointment {AppointmentId}. AttemptCount={AttemptCount}, Error={Error}",
                appointmentId,
                emailResult.AttemptCount,
                emailResult.Error);
        }
    }
}
