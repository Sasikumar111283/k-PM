using Hangfire;
using PropelIQ.Api.Modules.Risk.Jobs;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface INoShowRiskOrchestrator
{
    Task TriggerAssessmentAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    Task TriggerAssessmentAfterIntakeCompletionAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);
}

public sealed class NoShowRiskOrchestrator : INoShowRiskOrchestrator
{
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<NoShowRiskOrchestrator> _logger;

    public NoShowRiskOrchestrator(
        IBackgroundJobClient backgroundJobClient,
        ILogger<NoShowRiskOrchestrator> logger)
    {
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public Task TriggerAssessmentAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        _backgroundJobClient.Enqueue<INoShowRiskScoringJob>(
            job => job.ExecuteAsync(appointmentId, CancellationToken.None));

        _logger.LogInformation(
            "No-show risk scoring enqueued for appointment {AppointmentId} after booking confirmation.",
            appointmentId);

        return Task.CompletedTask;
    }

    public Task TriggerAssessmentAfterIntakeCompletionAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        _backgroundJobClient.Enqueue<INoShowRiskScoringJob>(
            job => job.ExecuteAsync(appointmentId, CancellationToken.None));

        _logger.LogInformation(
            "No-show risk re-scoring enqueued for appointment {AppointmentId} after intake completion update.",
            appointmentId);

        return Task.CompletedTask;
    }
}
