using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.CalendarSync.Services;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Models;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface IAppointmentLifecycleService
{
    Task<CancelAppointmentResponse> CancelAsync(
        string patientId,
        string actorRole,
        string? sourceIp,
        Guid appointmentId,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<RescheduleContextResponse?> GetRescheduleContextAsync(
        string patientId,
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<RescheduleAppointmentResponse> RescheduleAsync(
        string patientId,
        string actorRole,
        string? sourceIp,
        Guid appointmentId,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class AppointmentLifecycleService : IAppointmentLifecycleService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly ISlotAvailabilityCacheService _slotAvailabilityCacheService;
    private readonly ISlotLifecycleService _slotLifecycleService;
    private readonly ICalendarSyncService _calendarSyncService;
    private readonly ILogger<AppointmentLifecycleService> _logger;

    public AppointmentLifecycleService(
        PropelIQDbContext dbContext,
        ISlotAvailabilityCacheService slotAvailabilityCacheService,
        ISlotLifecycleService slotLifecycleService,
        ICalendarSyncService calendarSyncService,
        ILogger<AppointmentLifecycleService> logger)
    {
        _dbContext = dbContext;
        _slotAvailabilityCacheService = slotAvailabilityCacheService;
        _slotLifecycleService = slotLifecycleService;
        _calendarSyncService = calendarSyncService;
        _logger = logger;
    }

    public async Task<CancelAppointmentResponse> CancelAsync(
        string patientId,
        string actorRole,
        string? sourceIp,
        Guid appointmentId,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.ConfirmCancellation)
        {
            return new CancelAppointmentResponse(
                Success: false,
                Code: "CANCEL_CONFIRMATION_REQUIRED",
                Message: "Please confirm cancellation before continuing.",
                AppointmentId: appointmentId,
                AppointmentStatus: null,
                ReleasedSlotId: null);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var appointment = await _dbContext.Appointments
            .Include(candidate => candidate.Slot)
            .FirstOrDefaultAsync(
                candidate => candidate.AppointmentId == appointmentId && candidate.PatientId == patientId,
                cancellationToken);

        if (appointment is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new CancelAppointmentResponse(
                Success: false,
                Code: "APPOINTMENT_NOT_FOUND",
                Message: "Appointment was not found.",
                AppointmentId: appointmentId,
                AppointmentStatus: null,
                ReleasedSlotId: null);
        }

        if (appointment.Status == AppointmentStatus.Arrived)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new CancelAppointmentResponse(
                Success: false,
                Code: "APPOINTMENT_ARRIVED_BLOCKED",
                Message: "Appointment check-in has already been recorded - contact reception to cancel.",
                AppointmentId: appointmentId,
                AppointmentStatus: appointment.Status.ToString(),
                ReleasedSlotId: null);
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new CancelAppointmentResponse(
                Success: false,
                Code: "APPOINTMENT_NOT_CANCELLABLE",
                Message: "Only confirmed appointments can be cancelled.",
                AppointmentId: appointmentId,
                AppointmentStatus: appointment.Status.ToString(),
                ReleasedSlotId: null);
        }

        var slot = appointment.Slot;
        if (slot is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new CancelAppointmentResponse(
                Success: false,
                Code: "CANCELLATION_RETRY_REQUIRED",
                Message: "Cancellation could not be completed right now. Please retry.",
                AppointmentId: appointmentId,
                AppointmentStatus: appointment.Status.ToString(),
                ReleasedSlotId: null);
        }

        appointment.Status = AppointmentStatus.Cancelled;
        slot.Status = SlotStatus.Available;

        _dbContext.AuditLogs.Add(CreateCancellationAudit(
            actorUserId: patientId,
            actorRole: actorRole,
            appointmentId: appointment.AppointmentId,
            sourceIp: sourceIp,
            contextJson: BuildAuditContextJson(
                reason: request.CancellationReason,
                originalStatus: AppointmentStatus.Confirmed.ToString(),
                operation: "cancel")));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning(ex, "Cancellation concurrency conflict for appointmentId {AppointmentId}.", appointmentId);

            return new CancelAppointmentResponse(
                Success: false,
                Code: "CANCELLATION_RETRY_REQUIRED",
                Message: "Cancellation could not be completed right now. Please retry.",
                AppointmentId: appointmentId,
                AppointmentStatus: null,
                ReleasedSlotId: null);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Cancellation transaction failed for appointmentId {AppointmentId}.", appointmentId);

            return new CancelAppointmentResponse(
                Success: false,
                Code: "CANCELLATION_RETRY_REQUIRED",
                Message: "Cancellation could not be completed right now. Please retry.",
                AppointmentId: appointmentId,
                AppointmentStatus: null,
                ReleasedSlotId: null);
        }

        await RunPostReleaseActionsAsync(slot.SlotId, slot.StartDateTime, cancellationToken);

        return new CancelAppointmentResponse(
            Success: true,
            Code: "APPOINTMENT_CANCELLED",
            Message: "Appointment cancelled successfully.",
            AppointmentId: appointment.AppointmentId,
            AppointmentStatus: AppointmentStatus.Cancelled.ToString(),
            ReleasedSlotId: slot.SlotId);
    }

    public async Task<RescheduleContextResponse?> GetRescheduleContextAsync(
        string patientId,
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _dbContext.Appointments
            .AsNoTracking()
            .Include(candidate => candidate.Slot)
            .FirstOrDefaultAsync(
                candidate => candidate.AppointmentId == appointmentId && candidate.PatientId == patientId,
                cancellationToken);

        if (appointment is null)
        {
            return null;
        }

        return new RescheduleContextResponse(
            AppointmentId: appointment.AppointmentId,
            AppointmentType: appointment.AppointmentType.ToString(),
            CurrentSlotId: appointment.SlotId,
            CurrentSlotStartDateTimeUtc: DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc),
            CurrentSlotEndDateTimeUtc: DateTime.SpecifyKind(appointment.Slot.EndDateTime, DateTimeKind.Utc),
            SlotSearchPath: "/patient/appointments/slots");
    }

    public async Task<RescheduleAppointmentResponse> RescheduleAsync(
        string patientId,
        string actorRole,
        string? sourceIp,
        Guid appointmentId,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.ConfirmReschedule)
        {
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "RESCHEDULE_CONFIRMATION_REQUIRED",
                Message: "Please confirm reschedule before continuing.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: null);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var originalAppointment = await _dbContext.Appointments
            .Include(candidate => candidate.Slot)
            .FirstOrDefaultAsync(
                candidate => candidate.AppointmentId == appointmentId && candidate.PatientId == patientId,
                cancellationToken);

        if (originalAppointment is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "APPOINTMENT_NOT_FOUND",
                Message: "Appointment was not found.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: null);
        }

        if (originalAppointment.Status == AppointmentStatus.Arrived)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "APPOINTMENT_ARRIVED_BLOCKED",
                Message: "Appointment check-in has already been recorded - contact reception to cancel.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: originalAppointment.Status.ToString());
        }

        if (originalAppointment.Status != AppointmentStatus.Confirmed)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "APPOINTMENT_NOT_RESCHEDULABLE",
                Message: "Only confirmed appointments can be rescheduled.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: originalAppointment.Status.ToString());
        }

        var replacementSlot = await _dbContext.AppointmentSlots
            .FirstOrDefaultAsync(candidate => candidate.SlotId == request.NewSlotId, cancellationToken);

        if (replacementSlot is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "SLOT_NOT_FOUND",
                Message: "Requested slot was not found.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: null);
        }

        if (replacementSlot.Status != SlotStatus.Available && replacementSlot.Status != SlotStatus.Reserved)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "SLOT_JUST_TAKEN",
                Message: "Slot just taken. Please choose another slot.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: replacementSlot.SlotId,
                AppointmentStatus: null);
        }

        var currentSlot = originalAppointment.Slot;
        if (currentSlot is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "RESCHEDULE_RETRY_REQUIRED",
                Message: "Reschedule could not be completed right now. Please retry.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: null);
        }

        replacementSlot.Status = SlotStatus.Booked;
        currentSlot.Status = SlotStatus.Available;
        originalAppointment.Status = AppointmentStatus.Cancelled;

        var replacementAppointment = new Appointment
        {
            AppointmentId = Guid.NewGuid(),
            PatientId = patientId,
            SlotId = replacementSlot.SlotId,
            PreferredSlotId = request.PreferredSlotId,
            AppointmentType = originalAppointment.AppointmentType,
            Status = AppointmentStatus.Confirmed,
            InsurancePreCheckResult = originalAppointment.InsurancePreCheckResult,
            CreatedAt = DateTime.UtcNow,
        };

        _dbContext.Appointments.Add(replacementAppointment);

        _dbContext.AuditLogs.Add(CreateCancellationAudit(
            actorUserId: patientId,
            actorRole: actorRole,
            appointmentId: originalAppointment.AppointmentId,
            sourceIp: sourceIp,
            contextJson: BuildAuditContextJson(
                reason: null,
                originalStatus: AppointmentStatus.Confirmed.ToString(),
                operation: "reschedule",
                replacementAppointmentId: replacementAppointment.AppointmentId)));

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning(ex, "Reschedule concurrency conflict for appointmentId {AppointmentId}.", appointmentId);

            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "RESCHEDULE_RETRY_REQUIRED",
                Message: "Reschedule could not be completed right now. Please retry.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: null);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Reschedule transaction failed for appointmentId {AppointmentId}.", appointmentId);

            return new RescheduleAppointmentResponse(
                Success: false,
                Code: "RESCHEDULE_RETRY_REQUIRED",
                Message: "Reschedule could not be completed right now. Please retry.",
                OriginalAppointmentId: appointmentId,
                NewAppointmentId: null,
                NewSlotId: null,
                AppointmentStatus: null);
        }

        await RunPostReleaseActionsAsync(currentSlot.SlotId, currentSlot.StartDateTime, cancellationToken);

        try
        {
            await _slotLifecycleService.CancelReservedReleaseAsync(replacementSlot.SlotId, cancellationToken);
            await _slotAvailabilityCacheService.InvalidateBySlotDateAsync(replacementSlot.StartDateTime, cancellationToken);
            await _calendarSyncService.QueueReassignedSyncAsync(
                originalAppointment.AppointmentId,
                replacementAppointment.AppointmentId,
                "rescheduled",
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Post-reschedule cache/hold cleanup failed for replacement slotId {SlotId}.",
                replacementSlot.SlotId);
        }

        return new RescheduleAppointmentResponse(
            Success: true,
            Code: "APPOINTMENT_RESCHEDULED",
            Message: "Appointment rescheduled successfully.",
            OriginalAppointmentId: originalAppointment.AppointmentId,
            NewAppointmentId: replacementAppointment.AppointmentId,
            NewSlotId: replacementSlot.SlotId,
            AppointmentStatus: AppointmentStatus.Confirmed.ToString());
    }

    private async Task RunPostReleaseActionsAsync(
        Guid releasedSlotId,
        DateTime slotStartDateTimeUtc,
        CancellationToken cancellationToken)
    {
        try
        {
            await _slotLifecycleService.CancelReservedReleaseAsync(releasedSlotId, cancellationToken);
            await _slotAvailabilityCacheService.InvalidateBySlotDateAsync(slotStartDateTimeUtc, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Post-cancellation cache/hold cleanup failed for slotId {SlotId}.", releasedSlotId);
        }

        try
        {
            await _slotLifecycleService.TriggerSlotAvailableAutomationAsync(releasedSlotId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enqueue slot-available automation for slotId {SlotId}.", releasedSlotId);
        }
    }

    private static AuditLog CreateCancellationAudit(
        string actorUserId,
        string actorRole,
        Guid appointmentId,
        string? sourceIp,
        string contextJson)
    {
        return new AuditLog
        {
            AuditId = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActorRole = actorRole,
            Action = AuditAction.Update,
            EntityType = "Appointment",
            EntityId = appointmentId.ToString(),
            Timestamp = DateTime.UtcNow,
            SourceIPAddress = string.IsNullOrWhiteSpace(sourceIp) ? "unknown" : sourceIp,
            AdditionalContext = contextJson,
        };
    }

    private static string BuildAuditContextJson(
        string? reason,
        string originalStatus,
        string operation,
        Guid? replacementAppointmentId = null)
    {
        var normalizedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim().Replace("\"", "'");
        var replacementSegment = replacementAppointmentId.HasValue
            ? $",\"replacementAppointmentId\":\"{replacementAppointmentId.Value}\""
            : string.Empty;
        var reasonSegment = normalizedReason is null
            ? "\"reason\":null"
            : $"\"reason\":\"{normalizedReason}\"";

        return $"{{\"operation\":\"{operation}\",\"originalStatus\":\"{originalStatus}\",{reasonSegment}{replacementSegment}}}";
    }
}