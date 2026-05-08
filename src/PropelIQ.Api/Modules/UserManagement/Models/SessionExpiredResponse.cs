namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record SessionExpiredResponse(
    string Error,
    string Code,
    string Message,
    DateTime TimestampUtc)
{
    public static SessionExpiredResponse CreateDefault() =>
        new(
            Error: "Session expired",
            Code: "SESSION_EXPIRED",
            Message: "Session expired. Please sign in again.",
            TimestampUtc: DateTime.UtcNow);
}
