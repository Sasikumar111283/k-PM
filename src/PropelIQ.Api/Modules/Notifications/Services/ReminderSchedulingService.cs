using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Notifications.Configuration;
using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Notifications.Jobs;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Notifications.Services;

public interface IReminderSchedulingService
{
    Task ScheduleForAppointmentAsync(
        Guid appointmentId,
        NoShowRiskLevel? riskLevel,
        CancellationToken cancellationToken = default);
}

public sealed class ReminderSchedulingService : IReminderSchedulingService
{
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly HighRiskReminderPolicyOptions _policy;
    private readonly ILogger<ReminderSchedulingService> _logger;

    public ReminderSchedulingService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        IBackgroundJobClient backgroundJobClient,
        IOptions<HighRiskReminderPolicyOptions> policy,
        ILogger<ReminderSchedulingService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _backgroundJobClient = backgroundJobClient;
        _policy = policy.Value;
        _logger = logger;
    }

    public async Task ScheduleForAppointmentAsync(
        Guid appointmentId,
        NoShowRiskLevel? riskLevel,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            _logger.LogWarning(
                "Reminder scheduling skipped because appointment {AppointmentId} was not found.",
                appointmentId);
            return;
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            _logger.LogInformation(
                "Reminder scheduling skipped for appointment {AppointmentId} because status is {Status} (expected Confirmed).",
                appointmentId,
                appointment.Status);
            return;
        }

        var nowUtc = DateTime.UtcNow;
        var attempts = await BuildAttemptsAsync(
            dbContext,
            appointment.AppointmentType,
            DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc),
            riskLevel,
            cancellationToken);

        foreach (var attempt in attempts)
        {
            var delay = attempt.DispatchAtUtc - nowUtc;
            if (delay <= TimeSpan.Zero)
            {
                _backgroundJobClient.Enqueue<IHighRiskReminderDispatchJob>(
                    job => job.ExecuteAsync(
                        appointmentId,
                        attempt.Channel,
                        attempt.IntervalHours,
                        attempt.IsHighRiskExtra,
                        attempt.AttemptContext,
                        attempt.TemplateSnapshot,
                        CancellationToken.None));
            }
            else
            {
                _backgroundJobClient.Schedule<IHighRiskReminderDispatchJob>(
                    job => job.ExecuteAsync(
                        appointmentId,
                        attempt.Channel,
                        attempt.IntervalHours,
                        attempt.IsHighRiskExtra,
                        attempt.AttemptContext,
                        attempt.TemplateSnapshot,
                        CancellationToken.None),
                    delay);
            }
        }

        _logger.LogInformation(
            "Scheduled {AttemptCount} reminder attempt(s) for appointment {AppointmentId}. RiskLevel={RiskLevel}.",
            attempts.Count,
            appointmentId,
            riskLevel?.ToString() ?? "Pending");
    }

    private async Task<IReadOnlyList<ReminderDispatchAttempt>> BuildAttemptsAsync(
        PropelIQDbContext dbContext,
        AppointmentType appointmentType,
        DateTime slotStartUtc,
        NoShowRiskLevel? riskLevel,
        CancellationToken cancellationToken)
    {
        var results = new List<ReminderDispatchAttempt>();
        var dedupe = new HashSet<string>(StringComparer.Ordinal);

        var baselineConfigs = await dbContext.ReminderConfigurations
            .AsNoTracking()
            .Where(x => x.IsActive && x.AppointmentType == appointmentType)
            .ToListAsync(cancellationToken);

        var configuredIntervals = baselineConfigs
            .Select(x => x.ReminderIntervalHours)
            .Where(x => x > 0)
            .Distinct()
            .OrderByDescending(x => x)
            .ToList();

        if (configuredIntervals.Count == 0)
        {
            _logger.LogWarning(
                "No active ReminderConfiguration intervals found for {AppointmentType}. Falling back to default email reminders at 72h and 24h.",
                appointmentType);

            var fallbackIntervals = new[] { 72, 24 };
            foreach (var intervalHours in fallbackIntervals)
            {
                var dispatchAtUtc = slotStartUtc.AddHours(-intervalHours);
                var dedupeKey = $"baseline:{NotificationChannel.Email}:{intervalHours}";
                if (dedupe.Add(dedupeKey))
                {
                    results.Add(new ReminderDispatchAttempt(
                        NotificationChannel.Email,
                        intervalHours,
                        IsHighRiskExtra: false,
                        AttemptContext: dedupeKey,
                        TemplateSnapshot: null,
                        DispatchAtUtc: dispatchAtUtc));
                }
            }
        }
        else
        {
            foreach (var intervalHours in configuredIntervals)
            {
                var emailDispatchAtUtc = slotStartUtc.AddHours(-intervalHours);
                var emailContext = $"baseline:{NotificationChannel.Email}:{intervalHours}";
                var emailTemplate = baselineConfigs
                    .Where(x => x.ReminderIntervalHours == intervalHours && x.Channel == NotificationChannel.Email)
                    .Select(x => x.MessageTemplate)
                    .FirstOrDefault();

                if (dedupe.Add(emailContext))
                {
                    results.Add(new ReminderDispatchAttempt(
                        NotificationChannel.Email,
                        intervalHours,
                        IsHighRiskExtra: false,
                        AttemptContext: emailContext,
                        TemplateSnapshot: string.IsNullOrWhiteSpace(emailTemplate) ? null : emailTemplate,
                        DispatchAtUtc: emailDispatchAtUtc));
                }

                var smsDispatchAtUtc = slotStartUtc.AddHours(-intervalHours);
                var smsContext = $"baseline:{NotificationChannel.SMS}:{intervalHours}";
                var smsTemplate = baselineConfigs
                    .Where(x => x.ReminderIntervalHours == intervalHours && x.Channel == NotificationChannel.SMS)
                    .Select(x => x.MessageTemplate)
                    .FirstOrDefault();

                if (dedupe.Add(smsContext))
                {
                    results.Add(new ReminderDispatchAttempt(
                        NotificationChannel.SMS,
                        intervalHours,
                        IsHighRiskExtra: false,
                        AttemptContext: smsContext,
                        TemplateSnapshot: string.IsNullOrWhiteSpace(smsTemplate) ? null : smsTemplate,
                        DispatchAtUtc: smsDispatchAtUtc));
                }
            }
        }

        if (riskLevel == NoShowRiskLevel.High && _policy.Enabled)
        {
            var extraIntervals = _policy.AdditionalIntervalsHours
                .Where(x => x > 0)
                .Distinct()
                .OrderByDescending(x => x)
                .ToList();

            var channels = _policy.AdditionalChannels.Count == 0
                ? [NotificationChannel.SMS]
                : _policy.AdditionalChannels;

            foreach (var intervalHours in extraIntervals)
            {
                foreach (var channel in channels)
                {
                    var dispatchAtUtc = slotStartUtc.AddHours(-intervalHours);
                    var attemptContext = $"high-risk-extra:{channel}:{intervalHours}";
                    if (!dedupe.Add(attemptContext))
                    {
                        continue;
                    }

                    results.Add(new ReminderDispatchAttempt(
                        channel,
                        intervalHours,
                        IsHighRiskExtra: true,
                        AttemptContext: attemptContext,
                        TemplateSnapshot: null,
                        DispatchAtUtc: dispatchAtUtc));
                }
            }
        }

        return results;
    }

    private sealed record ReminderDispatchAttempt(
        NotificationChannel Channel,
        int IntervalHours,
        bool IsHighRiskExtra,
        string AttemptContext,
        string? TemplateSnapshot,
        DateTime DispatchAtUtc);
}
