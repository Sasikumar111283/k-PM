using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Queue.Services;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.WalkIn.Contracts;
using System.Text.Json;

namespace PropelIQ.Api.Modules.WalkIn.Services;

public interface IWalkInBookingService
{
    Task<CreateWalkInBookingResponse> CreateAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        CreateWalkInBookingRequest request,
        CancellationToken cancellationToken = default);
}

internal sealed record AccountProvisionResult(
    bool Success,
    string? PatientId,
    string? FailureCode,
    string? FailureMessage);

public sealed class WalkInBookingService : IWalkInBookingService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly ISameDayQueueService _sameDayQueueService;
    private readonly ILogger<WalkInBookingService> _logger;

    public WalkInBookingService(
        PropelIQDbContext dbContext,
        UserManager<AppUser> userManager,
        ISameDayQueueService sameDayQueueService,
        ILogger<WalkInBookingService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _sameDayQueueService = sameDayQueueService;
        _logger = logger;
    }

    public async Task<CreateWalkInBookingResponse> CreateAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        CreateWalkInBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        var (firstName, lastName) = SplitName(request.FullName);

        string? linkedPatientId = null;
        AccountProvisionResult accountResult = new(false, null, null, null);

        if (request.LinkMode == WalkInPatientLinkMode.LinkExisting)
        {
            var existingPatient = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(user => user.Id == request.ExistingPatientId, cancellationToken);

            if (existingPatient is null)
            {
                return new CreateWalkInBookingResponse(
                    Success: false,
                    Code: "PATIENT_NOT_FOUND",
                    Message: "Selected patient was not found.",
                    AppointmentId: null,
                    QueueEntryId: null,
                    QueuePosition: null,
                    AssignedSlotId: null,
                    AppointmentStatus: null,
                    PatientId: null,
                    AccountCreated: false,
                    AccountFailureCode: null,
                    AccountFailureMessage: null);
            }

            linkedPatientId = existingPatient.Id;
        }

        if (request.CreatePatientAccount && request.LinkMode == WalkInPatientLinkMode.CreateNew)
        {
            accountResult = await TryCreatePatientAccountAsync(request, firstName, lastName, cancellationToken);
            if (accountResult.Success)
            {
                linkedPatientId = accountResult.PatientId;
            }
        }

        if (string.IsNullOrWhiteSpace(linkedPatientId))
        {
            var walkInProfile = await CreateWalkInProfileAsync(firstName, lastName, request.PhoneNumber, cancellationToken);
            linkedPatientId = walkInProfile.Id;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var (assignedSlotId, appointmentSlotId) = await ResolveSlotAssignmentAsync(
                request,
                cancellationToken);

            var appointment = new Appointment
            {
                AppointmentId = Guid.NewGuid(),
                PatientId = linkedPatientId,
                SlotId = appointmentSlotId,
                AppointmentType = request.AppointmentType,
                Status = AppointmentStatus.WalkInConfirmed,
                CreatedAt = DateTime.UtcNow,
                IsNewPatient = request.LinkMode != WalkInPatientLinkMode.LinkExisting,
            };

            _dbContext.Appointments.Add(appointment);

            var queueEntry = await _sameDayQueueService.EnqueueAsync(
                patientId: linkedPatientId,
                appointmentId: appointment.AppointmentId,
                slotId: assignedSlotId,
                queueDate: DateOnly.FromDateTime(DateTime.UtcNow),
                actorUserId: actorUserId,
                actorRole: actorRole,
                sourceIp: sourceIp,
                cancellationToken: cancellationToken);

            _dbContext.AuditLogs.Add(new AuditLog
            {
                AuditId = Guid.NewGuid(),
                ActorUserId = actorUserId,
                ActorRole = actorRole,
                Action = AuditAction.Create,
                EntityType = "Appointment",
                EntityId = appointment.AppointmentId.ToString(),
                Timestamp = DateTime.UtcNow,
                SourceIPAddress = sourceIp,
                AdditionalContext = JsonSerializer.Serialize(new
                {
                    eventType = "WALKIN_BOOKING_CREATED",
                    queueEntryId = queueEntry.QueueEntryId,
                }),
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new CreateWalkInBookingResponse(
                Success: true,
                Code: "WALKIN_BOOKING_CREATED",
                Message: "Walk-in booking created.",
                AppointmentId: appointment.AppointmentId,
                QueueEntryId: queueEntry.QueueEntryId,
                QueuePosition: queueEntry.QueuePosition,
                AssignedSlotId: assignedSlotId,
                AppointmentStatus: appointment.Status.ToString(),
                PatientId: linkedPatientId,
                AccountCreated: accountResult.Success,
                AccountFailureCode: accountResult.FailureCode,
                AccountFailureMessage: accountResult.FailureMessage);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Walk-in booking transaction failed.");

            return new CreateWalkInBookingResponse(
                Success: false,
                Code: "WALKIN_BOOKING_FAILED",
                Message: "Walk-in booking could not be completed.",
                AppointmentId: null,
                QueueEntryId: null,
                QueuePosition: null,
                AssignedSlotId: null,
                AppointmentStatus: null,
                PatientId: null,
                AccountCreated: accountResult.Success,
                AccountFailureCode: accountResult.FailureCode,
                AccountFailureMessage: accountResult.FailureMessage);
        }
    }

    private async Task<(Guid? AssignedSlotId, Guid AppointmentSlotId)> ResolveSlotAssignmentAsync(
        CreateWalkInBookingRequest request,
        CancellationToken cancellationToken)
    {
        AppointmentSlot? selectedSlot = null;

        if (request.SlotId.HasValue)
        {
            selectedSlot = await _dbContext.AppointmentSlots
                .FirstOrDefaultAsync(slot => slot.SlotId == request.SlotId.Value, cancellationToken);

            if (selectedSlot is null)
            {
                throw new DbUpdateException("Requested slot was not found.");
            }
        }
        else if (!request.QueueOnly)
        {
            var todayUtc = DateTime.UtcNow.Date;
            var tomorrowUtc = todayUtc.AddDays(1);

            selectedSlot = await _dbContext.AppointmentSlots
                .Where(slot => slot.StartDateTime >= todayUtc && slot.StartDateTime < tomorrowUtc)
                .Where(slot => slot.Status == SlotStatus.Available)
                .OrderBy(slot => slot.StartDateTime)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (selectedSlot is not null)
        {
            if (selectedSlot.Status != SlotStatus.Available && selectedSlot.Status != SlotStatus.Reserved)
            {
                throw new DbUpdateException("Requested slot is no longer available.");
            }

            selectedSlot.Status = SlotStatus.Booked;
            return (selectedSlot.SlotId, selectedSlot.SlotId);
        }

        var placeholderSlot = new AppointmentSlot
        {
            SlotId = Guid.NewGuid(),
            StartDateTime = DateTime.UtcNow,
            EndDateTime = DateTime.UtcNow.AddMinutes(15),
            Status = SlotStatus.Reserved,
        };

        _dbContext.AppointmentSlots.Add(placeholderSlot);
        return (null, placeholderSlot.SlotId);
    }

    private async Task<AppUser> CreateWalkInProfileAsync(
        string firstName,
        string lastName,
        string phoneNumber,
        CancellationToken cancellationToken)
    {
        var email = $"walkin-{Guid.NewGuid():N}@local.invalid";

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phoneNumber.Trim(),
            Role = UserRole.Patient,
            EmailConfirmed = false,
            IsActive = false,
            CreatedAt = DateTime.UtcNow,
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }

    private async Task<AccountProvisionResult> TryCreatePatientAccountAsync(
        CreateWalkInBookingRequest request,
        string fallbackFirstName,
        string fallbackLastName,
        CancellationToken cancellationToken)
    {
        if (request.Account is null)
        {
            return new AccountProvisionResult(
                Success: false,
                PatientId: null,
                FailureCode: "ACCOUNT_PAYLOAD_MISSING",
                FailureMessage: "Account payload is missing.");
        }

        var email = request.Account.Email.Trim().ToLowerInvariant();
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = string.IsNullOrWhiteSpace(request.Account.FirstName) ? fallbackFirstName : request.Account.FirstName.Trim(),
            LastName = string.IsNullOrWhiteSpace(request.Account.LastName) ? fallbackLastName : request.Account.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            DateOfBirth = request.Account.DateOfBirth,
            Role = UserRole.Patient,
            EmailConfirmed = false,
            IsActive = false,
            CreatedAt = DateTime.UtcNow,
        };

        var createResult = await _userManager.CreateAsync(user, request.Account.Password);
        if (!createResult.Succeeded)
        {
            var firstError = createResult.Errors.FirstOrDefault();
            var isDuplicate = createResult.Errors.Any(error =>
                string.Equals(error.Code, "DuplicateUserName", StringComparison.OrdinalIgnoreCase)
                || string.Equals(error.Code, "DuplicateEmail", StringComparison.OrdinalIgnoreCase));

            return new AccountProvisionResult(
                Success: false,
                PatientId: null,
                FailureCode: isDuplicate ? "EMAIL_ALREADY_REGISTERED" : "ACCOUNT_CREATE_FAILED",
                FailureMessage: firstError?.Description ?? "Patient account creation failed.");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Patient");
        if (!roleResult.Succeeded)
        {
            _logger.LogWarning(
                "Walk-in account created for userId {UserId} but role assignment failed.",
                user.Id);
        }

        return new AccountProvisionResult(
            Success: true,
            PatientId: user.Id,
            FailureCode: null,
            FailureMessage: null);
    }

    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var normalized = (fullName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return (string.Empty, string.Empty);
        }

        var parts = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 1)
        {
            return (parts[0], string.Empty);
        }

        return (parts[0], string.Join(' ', parts.Skip(1)));
    }
}
