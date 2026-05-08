using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.CalendarSync.Services;
using PropelIQ.Api.Modules.Notifications.Services;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Services;
using PropelIQ.Api.Modules.Swap.Models;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.Swap.Services;

public interface IPreferredSlotSwapService
{
    Task<SwapExecutionResult> ExecuteAsync(
        Guid preferredSlotId,
        CancellationToken cancellationToken = default);
}

public sealed class PreferredSlotSwapService : IPreferredSlotSwapService
{
    private const int MaxAttempts = 2;

    private readonly PropelIQDbContext _dbContext;
    private readonly ISlotAvailabilityCacheService _slotAvailabilityCacheService;
    private readonly ISlotLifecycleService _slotLifecycleService;
    private readonly ICalendarSyncService _calendarSyncService;
    private readonly INotificationDispatchService _notificationDispatchService;
    private readonly IStaffAlertService _staffAlertService;
    private readonly ILogger<PreferredSlotSwapService> _logger;

    public PreferredSlotSwapService(
        PropelIQDbContext dbContext,
        ISlotAvailabilityCacheService slotAvailabilityCacheService,
        ISlotLifecycleService slotLifecycleService,
        ICalendarSyncService calendarSyncService,
        INotificationDispatchService notificationDispatchService,
        IStaffAlertService staffAlertService,
        ILogger<PreferredSlotSwapService> logger)
    {
        _dbContext = dbContext;
        _slotAvailabilityCacheService = slotAvailabilityCacheService;
        _slotLifecycleService = slotLifecycleService;
        _calendarSyncService = calendarSyncService;
        _notificationDispatchService = notificationDispatchService;
        _staffAlertService = staffAlertService;
        _logger = logger;
    }

    public async Task<SwapExecutionResult> ExecuteAsync(
        Guid preferredSlotId,
        CancellationToken cancellationToken = default)
    {
        SwapExecutionResult? lastResult = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var result = await ExecuteSingleAttemptAsync(preferredSlotId, attempt, cancellationToken);
            if (result.Success || result.Code != "SWAP_CONCURRENCY_CONFLICT")
            {
                return result;
            }

            lastResult = result;
        }

        await _staffAlertService.RecordSwapConflictAsync(
            preferredSlotId,
            lastResult?.AppointmentId,
            "Preferred-slot swap retried once and still conflicted.",
            cancellationToken);

        return new SwapExecutionResult(
            Success: false,
            Code: "SWAP_CONFLICT_ESCALATED",
            Message: "Swap conflict persisted after one retry and was escalated to staff.",
            PreferredSlotId: preferredSlotId,
            AppointmentId: lastResult?.AppointmentId,
            PreviousSlotId: lastResult?.PreviousSlotId,
            CurrentSlotId: null,
            AttemptCount: MaxAttempts);
    }

    private async Task<SwapExecutionResult> ExecuteSingleAttemptAsync(
        Guid preferredSlotId,
        int attempt,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        Appointment? candidateAppointment = null;
        AppointmentSlot? preferredSlot = null;
        AppointmentSlot? releasedSlot = null;
        AppUser? patient = null;

        try
        {
            preferredSlot = await _dbContext.AppointmentSlots
                .FirstOrDefaultAsync(
                    slot => slot.SlotId == preferredSlotId && slot.Status == SlotStatus.Available,
                    cancellationToken);

            if (preferredSlot is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new SwapExecutionResult(
                    Success: false,
                    Code: "PREFERRED_SLOT_NOT_AVAILABLE",
                    Message: "Preferred slot is no longer available for swapping.",
                    PreferredSlotId: preferredSlotId,
                    AppointmentId: null,
                    PreviousSlotId: null,
                    CurrentSlotId: null,
                    AttemptCount: attempt);
            }

            candidateAppointment = await _dbContext.Appointments
                .Include(appointment => appointment.Slot)
                .Include(appointment => appointment.Patient)
                .Where(appointment => appointment.PreferredSlotId == preferredSlotId)
                .Where(appointment => appointment.Status == AppointmentStatus.Confirmed)
                .Where(appointment => appointment.SlotId != preferredSlotId)
                .OrderBy(appointment => appointment.CreatedAt)
                .ThenBy(appointment => appointment.AppointmentId)
                .FirstOrDefaultAsync(cancellationToken);

            if (candidateAppointment is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new SwapExecutionResult(
                    Success: false,
                    Code: "SWAP_NO_ELIGIBLE_APPOINTMENT",
                    Message: "No appointment currently prefers this slot.",
                    PreferredSlotId: preferredSlotId,
                    AppointmentId: null,
                    PreviousSlotId: null,
                    CurrentSlotId: null,
                    AttemptCount: attempt);
            }

            releasedSlot = candidateAppointment.Slot;
            patient = candidateAppointment.Patient;

            if (releasedSlot is null || patient is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new SwapExecutionResult(
                    Success: false,
                    Code: "SWAP_RETRY_REQUIRED",
                    Message: "Swap could not be completed right now. Please retry.",
                    PreferredSlotId: preferredSlotId,
                    AppointmentId: candidateAppointment.AppointmentId,
                    PreviousSlotId: null,
                    CurrentSlotId: null,
                    AttemptCount: attempt);
            }

            preferredSlot.Status = SlotStatus.Booked;
            releasedSlot.Status = SlotStatus.Available;
            candidateAppointment.SlotId = preferredSlot.SlotId;
            candidateAppointment.PreferredSlotId = null;

            _dbContext.AuditLogs.Add(new AuditLog
            {
                AuditId = Guid.NewGuid(),
                ActorUserId = "system",
                ActorRole = "System",
                Action = AuditAction.Swap,
                EntityType = "Appointment",
                EntityId = candidateAppointment.AppointmentId.ToString(),
                Timestamp = DateTime.UtcNow,
                SourceIPAddress = "system",
                AdditionalContext = JsonSerializer.Serialize(new
                {
                    operation = "preferred-slot-swap",
                    attempt,
                    previousSlotId = releasedSlot.SlotId,
                    preferredSlotId,
                    patientId = candidateAppointment.PatientId,
                }),
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogWarning(
                ex,
                "Preferred-slot swap concurrency conflict for slot {PreferredSlotId} on attempt {Attempt}.",
                preferredSlotId,
                attempt);

            return new SwapExecutionResult(
                Success: false,
                Code: "SWAP_CONCURRENCY_CONFLICT",
                Message: "Concurrency conflict while executing preferred-slot swap.",
                PreferredSlotId: preferredSlotId,
                AppointmentId: candidateAppointment?.AppointmentId,
                PreviousSlotId: candidateAppointment?.SlotId,
                CurrentSlotId: null,
                AttemptCount: attempt);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogError(
                ex,
                "Preferred-slot swap transaction failed for slot {PreferredSlotId} on attempt {Attempt}.",
                preferredSlotId,
                attempt);

            return new SwapExecutionResult(
                Success: false,
                Code: "SWAP_RETRY_REQUIRED",
                Message: "Swap could not be completed right now. Please retry.",
                PreferredSlotId: preferredSlotId,
                AppointmentId: candidateAppointment?.AppointmentId,
                PreviousSlotId: candidateAppointment?.SlotId,
                CurrentSlotId: null,
                AttemptCount: attempt);
        }

        if (candidateAppointment is null || preferredSlot is null || releasedSlot is null || patient is null)
        {
            return new SwapExecutionResult(
                Success: false,
                Code: "SWAP_RETRY_REQUIRED",
                Message: "Swap could not be completed right now. Please retry.",
                PreferredSlotId: preferredSlotId,
                AppointmentId: null,
                PreviousSlotId: null,
                CurrentSlotId: null,
                AttemptCount: attempt);
        }

        await _notificationDispatchService.SendPreferredSlotSwapAsync(
            patient,
            candidateAppointment,
            releasedSlot,
            preferredSlot,
            cancellationToken);

        await InvalidateSwapDatesAsync(releasedSlot, preferredSlot, cancellationToken);

        await _slotLifecycleService.TriggerSlotAvailableAutomationAsync(releasedSlot.SlotId, cancellationToken);
        await _calendarSyncService.QueueSyncForAppointmentAsync(
            candidateAppointment.AppointmentId,
            "preferred-slot-swap",
            cancellationToken);

        return new SwapExecutionResult(
            Success: true,
            Code: "SWAP_COMPLETED",
            Message: "Preferred-slot swap completed successfully.",
            PreferredSlotId: preferredSlotId,
            AppointmentId: candidateAppointment.AppointmentId,
            PreviousSlotId: releasedSlot.SlotId,
            CurrentSlotId: preferredSlot.SlotId,
            AttemptCount: attempt);
    }

    private async Task InvalidateSwapDatesAsync(
        AppointmentSlot releasedSlot,
        AppointmentSlot preferredSlot,
        CancellationToken cancellationToken)
    {
        try
        {
            await _slotAvailabilityCacheService.InvalidateBySlotDateAsync(releasedSlot.StartDateTime, cancellationToken);

            if (releasedSlot.StartDateTime.Date != preferredSlot.StartDateTime.Date)
            {
                await _slotAvailabilityCacheService.InvalidateBySlotDateAsync(preferredSlot.StartDateTime, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Cache invalidation failed after preferred-slot swap for released slot {ReleasedSlotId} and preferred slot {PreferredSlotId}.",
                releasedSlot.SlotId,
                preferredSlot.SlotId);
        }
    }
}