using PropelIQ.Api.Modules.Notifications.Enums;

namespace PropelIQ.Api.Modules.Notifications.Models;

public sealed record ReminderTokenDefinition(
    string Token,
    string Description,
    IReadOnlyList<NotificationChannel> SupportedChannels);

public static class ReminderTokenCatalog
{
    public const string PatientName = "patient_name";
    public const string AppointmentDate = "appointment_date";
    public const string AppointmentTime = "appointment_time";
    public const string AppointmentType = "appointment_type";
    public const string CancellationLink = "cancellation_link";
    public const string RescheduleLink = "reschedule_link";
    public const string ReminderWindowHours = "reminder_window_hours";
    public const string AppointmentId = "appointment_id";

    public static readonly IReadOnlyCollection<string> SupportedTokenKeys =
    [
        PatientName,
        AppointmentDate,
        AppointmentTime,
        AppointmentType,
        CancellationLink,
        RescheduleLink,
        ReminderWindowHours,
        AppointmentId,
    ];

    public static IReadOnlyList<ReminderTokenDefinition> GetDefinitions() =>
    [
        new ReminderTokenDefinition("{{patient_name}}", "Patient full name.", [NotificationChannel.Email, NotificationChannel.SMS]),
        new ReminderTokenDefinition("{{appointment_date}}", "Appointment date in UTC (yyyy-MM-dd).", [NotificationChannel.Email, NotificationChannel.SMS]),
        new ReminderTokenDefinition("{{appointment_time}}", "Appointment start time in UTC (HH:mm).", [NotificationChannel.Email, NotificationChannel.SMS]),
        new ReminderTokenDefinition("{{appointment_type}}", "Appointment type label.", [NotificationChannel.Email, NotificationChannel.SMS]),
        new ReminderTokenDefinition("{{cancellation_link}}", "Patient cancellation link.", [NotificationChannel.Email, NotificationChannel.SMS]),
        new ReminderTokenDefinition("{{reschedule_link}}", "Patient reschedule link.", [NotificationChannel.Email]),
        new ReminderTokenDefinition("{{reminder_window_hours}}", "Reminder window in hours.", [NotificationChannel.Email, NotificationChannel.SMS]),
        new ReminderTokenDefinition("{{appointment_id}}", "Appointment identifier.", [NotificationChannel.Email, NotificationChannel.SMS]),
    ];
}
