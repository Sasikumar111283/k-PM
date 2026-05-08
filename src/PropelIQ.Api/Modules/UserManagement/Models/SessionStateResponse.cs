namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record SessionStateResponse(
    string Status,
    string Code,
    string Message,
    DateTime TimestampUtc)
{
    public static SessionStateResponse SignedOut() =>
        new(
            Status: "SIGNED_OUT",
            Code: "SESSION_SIGNED_OUT",
            Message: "Session signed out successfully.",
            TimestampUtc: DateTime.UtcNow);
}
