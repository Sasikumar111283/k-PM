namespace PropelIQ.Api.Modules.Waitlist.Models;

public sealed record WaitlistRemovalResponse(
    bool Success,
    string Code,
    string Message,
    Guid WaitlistEntryId);