namespace PropelIQ.Api.Modules.CalendarSync.Models;

public sealed record CalendarAuthStateRecord(
    string State,
    string PatientId,
    CalendarProvider Provider,
    string? ReturnUrl,
    DateTime ExpiresAtUtc);
