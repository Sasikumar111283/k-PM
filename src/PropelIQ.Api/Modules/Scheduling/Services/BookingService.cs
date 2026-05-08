using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.CalendarSync.Services;
using PropelIQ.Api.Modules.Insurance.Models;
using PropelIQ.Api.Modules.Insurance.Services;
using PropelIQ.Api.Modules.Notifications.Services;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Models;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface IBookingService
{
    Task<BookingConfirmResponse> ConfirmBookingAsync(
        string patientId,
        BookingConfirmRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class BookingService : IBookingService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly ISlotAvailabilityCacheService _slotAvailabilityCacheService;
    private readonly ISlotLifecycleService _slotLifecycleService;
    private readonly IInsurancePreCheckService _insurancePreCheckService;
    private readonly IConfirmationDocumentService _confirmationDocumentService;
    private readonly INoShowRiskOrchestrator _noShowRiskOrchestrator;
    private readonly ICalendarSyncService _calendarSyncService;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        PropelIQDbContext dbContext,
        ISlotAvailabilityCacheService slotAvailabilityCacheService,
        ISlotLifecycleService slotLifecycleService,
        IInsurancePreCheckService insurancePreCheckService,
        IConfirmationDocumentService confirmationDocumentService,
        INoShowRiskOrchestrator noShowRiskOrchestrator,
        ICalendarSyncService calendarSyncService,
        ILogger<BookingService> logger)
    {
        _dbContext = dbContext;
        _slotAvailabilityCacheService = slotAvailabilityCacheService;
        _slotLifecycleService = slotLifecycleService;
        _insurancePreCheckService = insurancePreCheckService;
        _confirmationDocumentService = confirmationDocumentService;
        _noShowRiskOrchestrator = noShowRiskOrchestrator;
        _calendarSyncService = calendarSyncService;
        _logger = logger;
    }

    public async Task<BookingConfirmResponse> ConfirmBookingAsync(
        string patientId,
        BookingConfirmRequest request,
        CancellationToken cancellationToken = default)
    {
        var insuranceResult = await ResolveInsuranceResultAsync(request, cancellationToken);

        if (request.PreferredSlotId.HasValue)
        {
            var preferredSlotExists = await _dbContext.AppointmentSlots.AnyAsync(
                x => x.SlotId == request.PreferredSlotId.Value,
                cancellationToken);

            if (!preferredSlotExists)
            {
                return BuildFailure(
                    code: "PREFERRED_SLOT_NOT_FOUND",
                    message: "Preferred slot does not exist.",
                    slotId: request.SlotId,
                    preferredSlotId: request.PreferredSlotId,
                    preserveFormState: true,
                    reloadAvailability: false,
                    insuranceResult: insuranceResult);
            }
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var slot = await _dbContext.AppointmentSlots
            .FirstOrDefaultAsync(candidate => candidate.SlotId == request.SlotId, cancellationToken);

        if (slot is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return BuildFailure(
                code: "SLOT_NOT_FOUND",
                message: "Requested slot was not found.",
                slotId: request.SlotId,
                preferredSlotId: request.PreferredSlotId,
                preserveFormState: true,
                reloadAvailability: true,
                insuranceResult: insuranceResult);
        }

        if (slot.Status != SlotStatus.Available && slot.Status != SlotStatus.Reserved)
        {
            await transaction.RollbackAsync(cancellationToken);
            return BuildFailure(
                code: "SLOT_JUST_TAKEN",
                message: "Slot just taken. Please choose another slot.",
                slotId: request.SlotId,
                preferredSlotId: request.PreferredSlotId,
                preserveFormState: true,
                reloadAvailability: true,
                insuranceResult: insuranceResult);
        }

        slot.Status = SlotStatus.Booked;

        var appointment = new Entities.Appointment
        {
            AppointmentId = Guid.NewGuid(),
            PatientId = patientId,
            SlotId = slot.SlotId,
            PreferredSlotId = request.PreferredSlotId,
            AppointmentType = request.AppointmentType,
            Status = AppointmentStatus.Confirmed,
            InsurancePreCheckResult = insuranceResult.StatusLabel,
            CreatedAt = DateTime.UtcNow,
        };

        _dbContext.Appointments.Add(appointment);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning(ex, "Slot booking conflict for slotId {SlotId}.", request.SlotId);

            return BuildFailure(
                code: "SLOT_JUST_TAKEN",
                message: "Slot just taken. Please choose another slot.",
                slotId: request.SlotId,
                preferredSlotId: request.PreferredSlotId,
                preserveFormState: true,
                reloadAvailability: true,
                insuranceResult: insuranceResult);
        }

        await _slotLifecycleService.CancelReservedReleaseAsync(slot.SlotId, cancellationToken);
        await _slotAvailabilityCacheService.InvalidateBySlotDateAsync(slot.StartDateTime, cancellationToken);

        try
        {
            await _confirmationDocumentService.QueueBookingConfirmationAsync(appointment.AppointmentId, cancellationToken);
            await _noShowRiskOrchestrator.TriggerAssessmentAsync(appointment.AppointmentId, cancellationToken);
            await _calendarSyncService.QueueSyncForAppointmentAsync(
                appointment.AppointmentId,
                "booking-confirmed",
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Post-commit booking orchestration failed for appointmentId {AppointmentId}.",
                appointment.AppointmentId);
        }

        return new BookingConfirmResponse(
            Success: true,
            Code: "BOOKING_CONFIRMED",
            Message: "Booking confirmed.",
            AppointmentId: appointment.AppointmentId,
            ConfirmationDocumentDownloadPath: $"/api/v1/patient/appointments/{appointment.AppointmentId}/documents/confirmation-pdf",
            SlotId: slot.SlotId,
            PreferredSlotId: appointment.PreferredSlotId,
            AppointmentStatus: AppointmentStatus.Confirmed.ToString(),
            PreserveFormState: true,
            ReloadAvailability: false,
            InsurancePreCheckStatus: insuranceResult.StatusLabel,
            InsurancePreCheckDisclaimer: insuranceResult.Disclaimer);
    }

    private async Task<InsurancePreCheckResult> ResolveInsuranceResultAsync(
        BookingConfirmRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Insurance.ProviderName)
            || !string.IsNullOrWhiteSpace(request.Insurance.MemberId))
        {
            return await _insurancePreCheckService.RunSoftPreCheckAsync(request.Insurance, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.InsurancePreCheckResult))
        {
            _logger.LogInformation("Legacy insurance pre-check status was provided by client payload.");

            var mappedStatus = request.InsurancePreCheckResult.Trim() switch
            {
                "Verified" => InsurancePreCheckStatus.Verified,
                "Unverified" => InsurancePreCheckStatus.Unverified,
                "NotFound" => InsurancePreCheckStatus.NotFound,
                "Not Found" => InsurancePreCheckStatus.NotFound,
                "NotProvided" => InsurancePreCheckStatus.NotProvided,
                "Not Provided" => InsurancePreCheckStatus.NotProvided,
                "CheckUnavailable" => InsurancePreCheckStatus.CheckUnavailable,
                "Check Unavailable" => InsurancePreCheckStatus.CheckUnavailable,
                _ => InsurancePreCheckStatus.NotProvided,
            };

            return new InsurancePreCheckResult(
                Status: mappedStatus,
                StatusLabel: mappedStatus.ToStatusLabel(),
                Disclaimer: InsurancePreCheckDisclaimers.SoftCheckOnly,
                IsSoftCheckOnly: true,
                LookupTimedOut: mappedStatus == InsurancePreCheckStatus.CheckUnavailable);
        }

        return new InsurancePreCheckResult(
            Status: InsurancePreCheckStatus.NotProvided,
            StatusLabel: InsurancePreCheckStatus.NotProvided.ToStatusLabel(),
            Disclaimer: InsurancePreCheckDisclaimers.SoftCheckOnly,
            IsSoftCheckOnly: true,
            LookupTimedOut: false);
    }

    private static BookingConfirmResponse BuildFailure(
        string code,
        string message,
        Guid slotId,
        Guid? preferredSlotId,
        bool preserveFormState,
        bool reloadAvailability,
        InsurancePreCheckResult insuranceResult)
    {
        return new BookingConfirmResponse(
            Success: false,
            Code: code,
            Message: message,
            AppointmentId: null,
            ConfirmationDocumentDownloadPath: null,
            SlotId: slotId,
            PreferredSlotId: preferredSlotId,
            AppointmentStatus: null,
            PreserveFormState: preserveFormState,
            ReloadAvailability: reloadAvailability,
            InsurancePreCheckStatus: insuranceResult.StatusLabel,
            InsurancePreCheckDisclaimer: insuranceResult.Disclaimer);
    }
}
