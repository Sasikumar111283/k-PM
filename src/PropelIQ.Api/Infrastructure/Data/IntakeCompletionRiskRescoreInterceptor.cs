using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.Risk.Jobs;

namespace PropelIQ.Api.Infrastructure.Data;

public sealed class IntakeCompletionRiskRescoreInterceptor : SaveChangesInterceptor
{
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<IntakeCompletionRiskRescoreInterceptor> _logger;
    private readonly HashSet<Guid> _pendingAppointmentIds = [];

    public IntakeCompletionRiskRescoreInterceptor(
        IBackgroundJobClient backgroundJobClient,
        ILogger<IntakeCompletionRiskRescoreInterceptor> logger)
    {
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CollectPendingAppointments(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CollectPendingAppointments(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        EnqueuePendingRescoreJobs();
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        EnqueuePendingRescoreJobs();
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pendingAppointmentIds.Clear();
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pendingAppointmentIds.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void CollectPendingAppointments(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var entries = context.ChangeTracker.Entries<IntakeRecord>()
            .Where(entry => entry.Entity.AppointmentId != Guid.Empty)
            .Where(entry =>
                (entry.State == EntityState.Added && entry.Entity.IsConfirmedByPatient)
                || (entry.State == EntityState.Modified
                    && entry.Property(nameof(IntakeRecord.IsConfirmedByPatient)).IsModified
                    && entry.Entity.IsConfirmedByPatient));

        foreach (var entry in entries)
        {
            _pendingAppointmentIds.Add(entry.Entity.AppointmentId);
        }
    }

    private void EnqueuePendingRescoreJobs()
    {
        if (_pendingAppointmentIds.Count == 0)
        {
            return;
        }

        foreach (var appointmentId in _pendingAppointmentIds)
        {
            _backgroundJobClient.Enqueue<INoShowRiskScoringJob>(
                job => job.ExecuteAsync(appointmentId, CancellationToken.None));

            _logger.LogInformation(
                "Intake completion detected. No-show risk re-score enqueued for appointment {AppointmentId}.",
                appointmentId);
        }

        _pendingAppointmentIds.Clear();
    }
}
