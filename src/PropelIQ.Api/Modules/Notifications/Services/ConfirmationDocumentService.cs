using Hangfire;
using PropelIQ.Api.Modules.Notifications.Jobs;

namespace PropelIQ.Api.Modules.Notifications.Services;

public interface IConfirmationDocumentService
{
    Task QueueBookingConfirmationAsync(Guid appointmentId, CancellationToken cancellationToken = default);
}

public sealed class ConfirmationDocumentService : IConfirmationDocumentService
{
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<ConfirmationDocumentService> _logger;

    public ConfirmationDocumentService(
        IBackgroundJobClient backgroundJobClient,
        ILogger<ConfirmationDocumentService> logger)
    {
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public Task QueueBookingConfirmationAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        _backgroundJobClient.Enqueue<IAppointmentConfirmationPdfJob>(
            job => job.ExecuteAsync(appointmentId, CancellationToken.None));

        _logger.LogInformation(
            "Queued appointment confirmation PDF/email job for appointment {AppointmentId}.",
            appointmentId);

        return Task.CompletedTask;
    }
}
