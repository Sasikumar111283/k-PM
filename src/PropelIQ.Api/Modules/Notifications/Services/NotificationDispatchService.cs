using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Notifications.Adapters;
using PropelIQ.Api.Modules.Documents.Models;
using PropelIQ.Api.Modules.Notifications.Entities;
using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Notifications.Models;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.Waitlist.Entities;

namespace PropelIQ.Api.Modules.Notifications.Services;

public interface INotificationDispatchService
{
    Task<NotificationResult> SendWaitlistAvailabilityAsync(
        AppUser patient,
        WaitlistEntry waitlistEntry,
        AppointmentSlot slot,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationResult>> SendPreferredSlotSwapAsync(
        AppUser patient,
        Appointment appointment,
        AppointmentSlot previousSlot,
        AppointmentSlot preferredSlot,
        CancellationToken cancellationToken = default);

    Task<NotificationResult> SendAppointmentReminderAsync(
        Guid appointmentId,
        NotificationChannel channel,
        int reminderIntervalHours,
        bool isHighRiskExtra,
        string attemptContext,
        string? templateSnapshot,
        CancellationToken cancellationToken = default);

    Task<NotificationResult> SendAppointmentConfirmationEmailAsync(
        Guid appointmentId,
        AppointmentPdfPayload payload,
        byte[] pdfBytes,
        CancellationToken cancellationToken = default);
}

public sealed class NotificationDispatchService : INotificationDispatchService
{
    private static readonly Regex MergeTokenRegex =
        new(@"\{\{\s*(?<token>[a-zA-Z0-9_]+)\s*\}\}", RegexOptions.Compiled);

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly IConfiguration _configuration;
    private readonly IEmailAdapter _emailAdapter;
    private readonly ISmsAdapter _smsAdapter;
    private readonly ILogger<NotificationDispatchService> _logger;

    public NotificationDispatchService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        IConfiguration configuration,
        IEmailAdapter emailAdapter,
        ISmsAdapter smsAdapter,
        ILogger<NotificationDispatchService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _configuration = configuration;
        _emailAdapter = emailAdapter;
        _smsAdapter = smsAdapter;
        _logger = logger;
    }

    public async Task<NotificationResult> SendWaitlistAvailabilityAsync(
        AppUser patient,
        WaitlistEntry waitlistEntry,
        AppointmentSlot slot,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(patient.Email))
        {
            _logger.LogWarning(
                "Waitlist notification skipped because patient {PatientId} has no email address.",
                patient.Id);

            return new NotificationResult(false, "Email", string.Empty, "Failed", 0, "PATIENT_EMAIL_MISSING");
        }

        var bookingLink = BuildBookingLink(slot.SlotId, waitlistEntry.WaitlistEntryId);
        var fullName = string.Join(' ', new[] { patient.FirstName, patient.LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));
        var subject = "A slot matching your waitlist is available";
        var htmlBody = $"""
            <p>Hello {WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(fullName) ? patient.Email : fullName)},</p>
            <p>A slot matching your requested window of <strong>{waitlistEntry.DesiredFromDate:yyyy-MM-dd}</strong> to <strong>{waitlistEntry.DesiredToDate:yyyy-MM-dd}</strong> is now available.</p>
            <p>Available slot: <strong>{DateTime.SpecifyKind(slot.StartDateTime, DateTimeKind.Utc):u}</strong> to <strong>{DateTime.SpecifyKind(slot.EndDateTime, DateTimeKind.Utc):u}</strong>.</p>
            <p>Booking is first-come-first-served. Use the link below to continue booking:</p>
            <p><a href=\"{WebUtility.HtmlEncode(bookingLink)}\">Book this slot</a></p>
            <p>If you no longer want alerts for this request, you can remove the waitlist entry from your account.</p>
            """;

        return await _emailAdapter.SendAsync(patient.Email, subject, htmlBody, cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationResult>> SendPreferredSlotSwapAsync(
        AppUser patient,
        Appointment appointment,
        AppointmentSlot previousSlot,
        AppointmentSlot preferredSlot,
        CancellationToken cancellationToken = default)
    {
        var patientName = string.Join(' ', new[] { patient.FirstName, patient.LastName }.Where(value => !string.IsNullOrWhiteSpace(value))).Trim();
        var greetingName = string.IsNullOrWhiteSpace(patientName) ? patient.Email ?? "Patient" : patientName;
        var preferredStartUtc = DateTime.SpecifyKind(preferredSlot.StartDateTime, DateTimeKind.Utc);
        var preferredEndUtc = DateTime.SpecifyKind(preferredSlot.EndDateTime, DateTimeKind.Utc);
        var previousStartUtc = DateTime.SpecifyKind(previousSlot.StartDateTime, DateTimeKind.Utc);

        var subject = "Your appointment has been upgraded to your preferred slot";
        var htmlBody = $"""
            <p>Hello {WebUtility.HtmlEncode(greetingName)},</p>
            <p>Your appointment has been upgraded to your preferred slot.</p>
            <p><strong>New slot:</strong> {preferredStartUtc:u} to {preferredEndUtc:u}</p>
            <p>Your original slot ({previousStartUtc:u}) has been released.</p>
            """;

        var smsBody =
            $"PropelIQ update: your appointment moved to preferred slot {preferredStartUtc:u} - {preferredEndUtc:u}. " +
            "Your original slot has been released.";

        NotificationResult emailResult;
        if (string.IsNullOrWhiteSpace(patient.Email))
        {
            emailResult = new NotificationResult(false, "Email", string.Empty, "Failed", 0, "PATIENT_EMAIL_MISSING");
        }
        else
        {
            emailResult = await _emailAdapter.SendAsync(patient.Email, subject, htmlBody, cancellationToken);
        }

        NotificationResult smsResult;
        if (string.IsNullOrWhiteSpace(patient.PhoneNumber))
        {
            smsResult = new NotificationResult(false, "SMS", string.Empty, "Failed", 0, "PATIENT_PHONE_MISSING");
        }
        else
        {
            smsResult = await _smsAdapter.SendAsync(patient.PhoneNumber, smsBody, cancellationToken);
        }

        var results = new List<NotificationResult> { emailResult, smsResult };
        await WriteSwapNotificationLogAsync(appointment.AppointmentId, results, patient, cancellationToken);

        _logger.LogInformation(
            "Preferred-slot swap notification dispatch completed for appointment {AppointmentId}. Email status {EmailStatus}. SMS status {SmsStatus}.",
            appointment.AppointmentId,
            emailResult.Status,
            smsResult.Status);

        return results;
    }

    public async Task<NotificationResult> SendAppointmentReminderAsync(
        Guid appointmentId,
        NotificationChannel channel,
        int reminderIntervalHours,
        bool isHighRiskExtra,
        string attemptContext,
        string? templateSnapshot,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Patient)
            .Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            _logger.LogWarning(
                "Reminder dispatch skipped because appointment {AppointmentId} was not found.",
                appointmentId);

            return new NotificationResult(
                Success: false,
                Channel: channel.ToString(),
                Recipient: string.Empty,
                Status: "Failed",
                AttemptCount: 0,
                Error: "APPOINTMENT_NOT_FOUND");
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            return new NotificationResult(
                Success: false,
                Channel: channel.ToString(),
                Recipient: string.Empty,
                Status: "Skipped",
                AttemptCount: 0,
                Error: "APPOINTMENT_NOT_CONFIRMED");
        }

        var slotStartUtc = DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc);
        var cancellationLink = BuildCancellationLink(appointment.AppointmentId);
        var rescheduleLink = BuildRescheduleLink(appointment.AppointmentId);
        var patientName = string.Join(' ', new[] { appointment.Patient.FirstName, appointment.Patient.LastName }
            .Where(value => !string.IsNullOrWhiteSpace(value))).Trim();
        var resolvedPatientName = string.IsNullOrWhiteSpace(patientName)
            ? appointment.Patient.Email ?? "Patient"
            : patientName;

        var tokenValues = BuildReminderTokenValues(
            appointment,
            slotStartUtc,
            resolvedPatientName,
            cancellationLink,
            rescheduleLink,
            reminderIntervalHours);

        var resolvedTemplate = await ResolveReminderTemplateAsync(
            dbContext,
            appointment,
            channel,
            reminderIntervalHours,
            templateSnapshot,
            cancellationToken);

        var reminderSubject = "Appointment reminder";
        var defaultReminderHtmlBody = $"""
            <p>This is a reminder for your upcoming appointment.</p>
            <p><strong>Appointment:</strong> {appointment.AppointmentId}</p>
            <p><strong>Start:</strong> {slotStartUtc:u}</p>
            <p><strong>Type:</strong> {appointment.AppointmentType}</p>
            <p><strong>Reminder window:</strong> {reminderIntervalHours} hour(s) before start.</p>
            <p><a href=\"{WebUtility.HtmlEncode(cancellationLink)}\">Cancel appointment</a></p>
            <p><a href=\"{WebUtility.HtmlEncode(rescheduleLink)}\">Reschedule appointment</a></p>
            """;
        var reminderHtmlBody = string.IsNullOrWhiteSpace(resolvedTemplate)
            ? defaultReminderHtmlBody
            : RenderReminderTemplate(
                resolvedTemplate,
                tokenValues,
                appointmentId,
                NotificationChannel.Email,
                htmlEncodeValues: true);

        var defaultReminderSmsBody =
            $"PropelIQ reminder: {appointment.AppointmentType} appointment {appointment.AppointmentId} starts at {slotStartUtc:u} " +
            $"({reminderIntervalHours}h reminder). Cancel: {cancellationLink}";
        var reminderSmsBody = string.IsNullOrWhiteSpace(resolvedTemplate)
            ? defaultReminderSmsBody
            : RenderReminderTemplate(
                resolvedTemplate,
                tokenValues,
                appointmentId,
                NotificationChannel.SMS,
                htmlEncodeValues: false);

        if (channel == NotificationChannel.Email)
        {
            if (string.IsNullOrWhiteSpace(appointment.Patient.Email))
            {
                var emailMissingResult = new NotificationResult(
                    Success: false,
                    Channel: "Email",
                    Recipient: string.Empty,
                    Status: "Failed",
                    AttemptCount: 0,
                    Error: "PATIENT_EMAIL_MISSING");

                await WriteReminderNotificationLogAsync(
                    appointmentId,
                    NotificationChannel.Email,
                    emailMissingResult,
                    reminderIntervalHours,
                    isHighRiskExtra,
                    attemptContext,
                    cancellationToken);

                return emailMissingResult;
            }

            var emailResult = await _emailAdapter.SendAsync(
                appointment.Patient.Email,
                reminderSubject,
                reminderHtmlBody,
                cancellationToken);

            await WriteReminderNotificationLogAsync(
                appointmentId,
                NotificationChannel.Email,
                emailResult,
                reminderIntervalHours,
                isHighRiskExtra,
                attemptContext,
                cancellationToken);

            return emailResult;
        }

        if (string.IsNullOrWhiteSpace(appointment.Patient.PhoneNumber))
        {
            _logger.LogInformation(
                "SMS reminder skipped for appointment {AppointmentId} because patient phone number is missing.",
                appointmentId);

            return new NotificationResult(
                Success: false,
                Channel: "SMS",
                Recipient: string.Empty,
                Status: "Skipped",
                AttemptCount: 0,
                Error: "PATIENT_PHONE_MISSING");
        }

        var smsResult = await _smsAdapter.SendAsync(
            appointment.Patient.PhoneNumber,
            reminderSmsBody,
            cancellationToken);

        await WriteReminderNotificationLogAsync(
            appointmentId,
            NotificationChannel.SMS,
            smsResult,
            reminderIntervalHours,
            isHighRiskExtra,
            attemptContext,
            cancellationToken);

        if (!isHighRiskExtra || smsResult.Success || !IsSmsQuotaFailure(smsResult.Error))
        {
            return smsResult;
        }

        _logger.LogWarning(
            "SMS quota exhausted for high-risk extra reminder. Falling back to email-only. Appointment={AppointmentId}, AttemptContext={AttemptContext}.",
            appointmentId,
            attemptContext);

        if (string.IsNullOrWhiteSpace(appointment.Patient.Email))
        {
            return smsResult;
        }

        var fallbackEmailResult = await _emailAdapter.SendAsync(
            appointment.Patient.Email,
            reminderSubject,
            reminderHtmlBody,
            cancellationToken);

        await WriteReminderNotificationLogAsync(
            appointmentId,
            NotificationChannel.Email,
            fallbackEmailResult,
            reminderIntervalHours,
            isHighRiskExtra,
            $"{attemptContext}:email-fallback",
            cancellationToken);

        return fallbackEmailResult;
    }

    public async Task<NotificationResult> SendAppointmentConfirmationEmailAsync(
        Guid appointmentId,
        AppointmentPdfPayload payload,
        byte[] pdfBytes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(payload.PatientEmail))
        {
            var missingEmailResult = new NotificationResult(
                Success: false,
                Channel: "Email",
                Recipient: string.Empty,
                Status: "Failed",
                AttemptCount: 0,
                Error: "PATIENT_EMAIL_MISSING");

            await WriteConfirmationNotificationLogAsync(
                appointmentId,
                missingEmailResult,
                cancellationToken);

            return missingEmailResult;
        }

        var subject = "PropelIQ Appointment Confirmation";
        var htmlBody = $"""
            <p>Hello {WebUtility.HtmlEncode(payload.PatientName)},</p>
            <p>Your appointment has been confirmed.</p>
            <p><strong>Appointment:</strong> {payload.AppointmentId}</p>
            <p><strong>Date/Time:</strong> {payload.AppointmentStartUtc:u} - {payload.AppointmentEndUtc:u}</p>
            <p><strong>Type:</strong> {WebUtility.HtmlEncode(payload.AppointmentType)}</p>
            <p><strong>Instructions:</strong> {WebUtility.HtmlEncode(payload.PreAppointmentInstructions)}</p>
            <p>Your confirmation PDF is attached. You can also download it from your booking confirmation screen.</p>
            """;

        var emailResult = await _emailAdapter.SendAsync(
            payload.PatientEmail,
            subject,
            htmlBody,
            cancellationToken,
            [
                new EmailAttachment(
                    FileName: $"appointment-confirmation-{appointmentId:N}.pdf",
                    ContentType: "application/pdf",
                    Content: pdfBytes),
            ]);

        await WriteConfirmationNotificationLogAsync(
            appointmentId,
            emailResult,
            cancellationToken);

        return emailResult;
    }

    private async Task WriteSwapNotificationLogAsync(
        Guid appointmentId,
        IReadOnlyCollection<NotificationResult> results,
        AppUser patient,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        foreach (var result in results)
        {
            var channel = result.Channel.Equals("SMS", StringComparison.OrdinalIgnoreCase)
                ? NotificationChannel.SMS
                : NotificationChannel.Email;

            var fallbackRecipient = channel == NotificationChannel.Email
                ? patient.Email ?? string.Empty
                : patient.PhoneNumber ?? string.Empty;

            dbContext.NotificationLogs.Add(new NotificationLog
            {
                NotificationId = Guid.NewGuid(),
                AppointmentId = appointmentId,
                Channel = channel,
                RecipientContact = string.IsNullOrWhiteSpace(result.Recipient) ? fallbackRecipient : result.Recipient,
                MessageType = MessageType.SwapAlert,
                Status = result.Success ? NotificationStatus.Sent : NotificationStatus.Failed,
                AttemptCount = result.AttemptCount,
                LastAttemptAt = DateTime.UtcNow,
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task WriteReminderNotificationLogAsync(
        Guid appointmentId,
        NotificationChannel channel,
        NotificationResult result,
        int reminderIntervalHours,
        bool isHighRiskExtra,
        string attemptContext,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        dbContext.NotificationLogs.Add(new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            AppointmentId = appointmentId,
            Channel = channel,
            RecipientContact = string.IsNullOrWhiteSpace(result.Recipient) ? string.Empty : result.Recipient,
            MessageType = MessageType.Reminder,
            Status = result.Success ? NotificationStatus.Sent : NotificationStatus.Failed,
            AttemptCount = result.AttemptCount,
            LastAttemptAt = DateTime.UtcNow,
            ReminderIntervalHours = reminderIntervalHours,
            IsHighRiskExtraReminder = isHighRiskExtra,
            AttemptContext = attemptContext,
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static bool IsSmsQuotaFailure(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return false;
        }

        return error.Contains("quota", StringComparison.OrdinalIgnoreCase)
            || error.Contains("limit", StringComparison.OrdinalIgnoreCase)
            || error.Contains("too many", StringComparison.OrdinalIgnoreCase);
    }

    private string BuildBookingLink(Guid slotId, Guid waitlistEntryId)
    {
        var baseUrl = (_configuration["Registration:BaseUrl"] ?? string.Empty).TrimEnd('/');
        return $"{baseUrl}/patient/appointments/confirm?slotId={Uri.EscapeDataString(slotId.ToString())}&waitlistEntryId={Uri.EscapeDataString(waitlistEntryId.ToString())}";
    }

    private string BuildCancellationLink(Guid appointmentId)
    {
        var baseUrl = (_configuration["Registration:BaseUrl"] ?? string.Empty).TrimEnd('/');
        return $"{baseUrl}/api/v1/patient/appointments/{Uri.EscapeDataString(appointmentId.ToString())}/cancel";
    }

    private string BuildRescheduleLink(Guid appointmentId)
    {
        var baseUrl = (_configuration["Registration:BaseUrl"] ?? string.Empty).TrimEnd('/');
        return $"{baseUrl}/api/v1/patient/appointments/{Uri.EscapeDataString(appointmentId.ToString())}/reschedule-context";
    }

    private static IReadOnlyDictionary<string, string> BuildReminderTokenValues(
        Appointment appointment,
        DateTime slotStartUtc,
        string patientName,
        string cancellationLink,
        string rescheduleLink,
        int reminderIntervalHours)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [ReminderTokenCatalog.PatientName] = patientName,
            [ReminderTokenCatalog.AppointmentDate] = slotStartUtc.ToString("yyyy-MM-dd"),
            [ReminderTokenCatalog.AppointmentTime] = slotStartUtc.ToString("HH:mm"),
            [ReminderTokenCatalog.AppointmentType] = appointment.AppointmentType.ToString(),
            [ReminderTokenCatalog.CancellationLink] = cancellationLink,
            [ReminderTokenCatalog.RescheduleLink] = rescheduleLink,
            [ReminderTokenCatalog.ReminderWindowHours] = reminderIntervalHours.ToString(),
            [ReminderTokenCatalog.AppointmentId] = appointment.AppointmentId.ToString(),
        };
    }

    private string RenderReminderTemplate(
        string template,
        IReadOnlyDictionary<string, string> tokenValues,
        Guid appointmentId,
        NotificationChannel channel,
        bool htmlEncodeValues)
    {
        return MergeTokenRegex.Replace(template, match =>
        {
            var tokenKey = match.Groups["token"].Value.Trim().ToLowerInvariant();
            if (!ReminderTokenCatalog.SupportedTokenKeys.Contains(tokenKey))
            {
                LogUnsupportedToken(tokenKey, appointmentId, channel);
                return string.Empty;
            }

            if (!tokenValues.TryGetValue(tokenKey, out var value) || string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return htmlEncodeValues ? WebUtility.HtmlEncode(value) : value;
        });
    }

    private async Task<string?> ResolveReminderTemplateAsync(
        PropelIQDbContext dbContext,
        Appointment appointment,
        NotificationChannel channel,
        int reminderIntervalHours,
        string? templateSnapshot,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(templateSnapshot))
        {
            return templateSnapshot;
        }

        var configuredTemplate = await dbContext.ReminderConfigurations
            .AsNoTracking()
            .Where(x => x.IsActive
                && x.AppointmentType == appointment.AppointmentType
                && x.Channel == channel
                && x.ReminderIntervalHours == reminderIntervalHours)
            .Select(x => x.MessageTemplate)
            .FirstOrDefaultAsync(cancellationToken);

        return string.IsNullOrWhiteSpace(configuredTemplate) ? null : configuredTemplate;
    }

    private void LogUnsupportedToken(string tokenKey, Guid appointmentId, NotificationChannel channel)
    {
        _logger.LogWarning(
            "Unsupported reminder merge token '{Token}' encountered. AppointmentId={AppointmentId}, Channel={Channel}. Token rendered as empty string.",
            tokenKey,
            appointmentId,
            channel);
    }

    private async Task WriteConfirmationNotificationLogAsync(
        Guid appointmentId,
        NotificationResult result,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        dbContext.NotificationLogs.Add(new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            AppointmentId = appointmentId,
            Channel = NotificationChannel.Email,
            RecipientContact = string.IsNullOrWhiteSpace(result.Recipient) ? string.Empty : result.Recipient,
            MessageType = MessageType.Confirmation,
            Status = result.Success ? NotificationStatus.Sent : NotificationStatus.Failed,
            AttemptCount = result.AttemptCount,
            LastAttemptAt = DateTime.UtcNow,
            AttemptContext = "confirmation-pdf-email",
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}