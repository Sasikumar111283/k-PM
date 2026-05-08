using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Notifications.Services;
using PropelIQ.Api.Modules.Risk.Models;
using PropelIQ.Api.Modules.Risk.Services;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Risk.Jobs;

public interface INoShowRiskScoringJob
{
    Task ExecuteAsync(Guid appointmentId, CancellationToken cancellationToken = default);
}

public sealed class NoShowRiskScoringJob : INoShowRiskScoringJob
{
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly INoShowRiskRuleEngine _ruleEngine;
    private readonly IReminderSchedulingService _reminderSchedulingService;
    private readonly ILogger<NoShowRiskScoringJob> _logger;

    public NoShowRiskScoringJob(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        INoShowRiskRuleEngine ruleEngine,
        IReminderSchedulingService reminderSchedulingService,
        ILogger<NoShowRiskScoringJob> logger)
    {
        _dbContextFactory = dbContextFactory;
        _ruleEngine = ruleEngine;
        _reminderSchedulingService = reminderSchedulingService;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var appointment = await dbContext.Appointments
            .Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            _logger.LogWarning("No-show risk scoring skipped. Appointment {AppointmentId} was not found.", appointmentId);
            return;
        }

        var priorAppointments = await dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Slot)
            .Where(x => x.PatientId == appointment.PatientId)
            .Where(x => x.AppointmentId != appointment.AppointmentId)
            .Where(x => x.CreatedAt < appointment.CreatedAt)
            .ToListAsync(cancellationToken);

        var isNewPatient = priorAppointments.Count == 0;
        var priorNoShowCount = priorAppointments
            .Count(x => x.Status == AppointmentStatus.Cancelled && x.Slot.StartDateTime <= DateTime.UtcNow);

        var intakeCompleted = await dbContext.IntakeRecords
            .AsNoTracking()
            .AnyAsync(x => x.AppointmentId == appointment.AppointmentId && x.IsConfirmedByPatient, cancellationToken);

        var leadTimeHours = Math.Max(0, (appointment.Slot.StartDateTime - appointment.CreatedAt).TotalHours);

        var input = new NoShowRiskRuleInput(
            PriorNoShowCount: priorNoShowCount,
            LeadTimeHours: leadTimeHours,
            InsurancePreCheckStatus: appointment.InsurancePreCheckResult ?? string.Empty,
            IsIntakeCompleted: intakeCompleted,
            IsNewPatient: isNewPatient);

        var result = _ruleEngine.Compute(input);

        appointment.NoShowRiskScore = result.Score;
        appointment.NoShowRiskLevel = result.Level;
        appointment.IsNewPatient = result.IsNewPatientIndicator;

        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await _reminderSchedulingService.ScheduleForAppointmentAsync(
                appointment.AppointmentId,
                appointment.NoShowRiskLevel,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Reminder scheduling failed after risk scoring for appointment {AppointmentId}.",
                appointment.AppointmentId);
        }

        _logger.LogInformation(
            "No-show risk scoring completed for appointment {AppointmentId}. Score={Score}, Level={Level}, NewPatient={IsNewPatient}, Fallback={UsedFallback}, Reason={ReasonCode}.",
            appointment.AppointmentId,
            result.Score,
            result.Level,
            result.IsNewPatientIndicator,
            result.UsedFallback,
            result.ReasonCode);
    }
}
