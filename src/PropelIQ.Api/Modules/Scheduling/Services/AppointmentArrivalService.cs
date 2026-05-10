using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Models;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface IAppointmentArrivalService
{
    Task<MarkAppointmentArrivedResponse> MarkArrivedAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid appointmentId,
        MarkAppointmentArrivedRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class AppointmentArrivalService : IAppointmentArrivalService
{
    private const int MaxRetries = 2;

    private readonly PropelIQDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<AppointmentArrivalService> _logger;

    public AppointmentArrivalService(
        PropelIQDbContext dbContext,
        IAuditLogService auditLogService,
        ILogger<AppointmentArrivalService> logger)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<MarkAppointmentArrivedResponse> MarkArrivedAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid appointmentId,
        MarkAppointmentArrivedRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedLateArrivalNote = NormalizeLateArrivalNote(request.LateArrivalNote);

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var appointment = await _dbContext.Appointments
                    .Include(candidate => candidate.Slot)
                    .FirstOrDefaultAsync(candidate => candidate.AppointmentId == appointmentId, cancellationToken);

                if (appointment is null)
                {
                    return new MarkAppointmentArrivedResponse(
                        Success: false,
                        Code: "APPOINTMENT_NOT_FOUND",
                        Message: "Appointment was not found.",
                        AppointmentId: appointmentId,
                        AppointmentStatus: null,
                        ArrivedAtUtc: null,
                        LateArrivalNote: null,
                        Idempotent: false);
                }

                if (appointment.Status == AppointmentStatus.Arrived)
                {
                    _logger.LogWarning(
                        "Idempotent arrival replay ignored for appointmentId {AppointmentId} by actorUserId {ActorUserId}.",
                        appointmentId,
                        actorUserId);

                    await transaction.RollbackAsync(cancellationToken);

                    return new MarkAppointmentArrivedResponse(
                        Success: true,
                        Code: "APPOINTMENT_ALREADY_ARRIVED",
                        Message: "Appointment arrival has already been recorded.",
                        AppointmentId: appointment.AppointmentId,
                        AppointmentStatus: appointment.Status.ToString(),
                        ArrivedAtUtc: appointment.ArrivedAt,
                        LateArrivalNote: appointment.LateArrivalNote,
                        Idempotent: true);
                }

                if (appointment.Status != AppointmentStatus.Confirmed
                    && appointment.Status != AppointmentStatus.WalkInConfirmed)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    return new MarkAppointmentArrivedResponse(
                        Success: false,
                        Code: "APPOINTMENT_NOT_ARRIVABLE",
                        Message: "Only confirmed appointments can be marked as arrived.",
                        AppointmentId: appointment.AppointmentId,
                        AppointmentStatus: appointment.Status.ToString(),
                        ArrivedAtUtc: appointment.ArrivedAt,
                        LateArrivalNote: appointment.LateArrivalNote,
                        Idempotent: false);
                }

                var arrivedAtUtc = DateTime.UtcNow;
                var scheduledStartUtc = DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc);
                var isLateArrival = arrivedAtUtc > scheduledStartUtc;

                appointment.Status = AppointmentStatus.Arrived;
                appointment.ArrivedAt = arrivedAtUtc;
                appointment.LateArrivalNote = normalizedLateArrivalNote;

                _auditLogService.AddAppointmentCheckInAudit(
                    actorUserId,
                    actorRole,
                    sourceIp,
                    appointment.AppointmentId,
                    appointment.PatientId,
                    arrivedAtUtc,
                    isLateArrival,
                    normalizedLateArrivalNote);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new MarkAppointmentArrivedResponse(
                    Success: true,
                    Code: "APPOINTMENT_ARRIVED",
                    Message: isLateArrival
                        ? "Late arrival recorded successfully."
                        : "Appointment arrival recorded successfully.",
                    AppointmentId: appointment.AppointmentId,
                    AppointmentStatus: appointment.Status.ToString(),
                    ArrivedAtUtc: appointment.ArrivedAt,
                    LateArrivalNote: appointment.LateArrivalNote,
                    Idempotent: false);
            }
            catch (DbUpdateConcurrencyException ex) when (attempt < MaxRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "Arrival concurrency conflict for appointmentId {AppointmentId}. Retrying.", appointmentId);
                _dbContext.ChangeTracker.Clear();
            }
            catch (DbUpdateException ex) when (attempt < MaxRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "Arrival persistence failure for appointmentId {AppointmentId}. Retrying.", appointmentId);
                _dbContext.ChangeTracker.Clear();
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        return new MarkAppointmentArrivedResponse(
            Success: false,
            Code: "ARRIVAL_RETRY_REQUIRED",
            Message: "Arrival could not be completed right now. Please retry.",
            AppointmentId: appointmentId,
            AppointmentStatus: null,
            ArrivedAtUtc: null,
            LateArrivalNote: null,
            Idempotent: false);
    }

    private static string? NormalizeLateArrivalNote(string? lateArrivalNote)
    {
        return string.IsNullOrWhiteSpace(lateArrivalNote)
            ? null
            : lateArrivalNote.Trim();
    }
}