namespace PropelIQ.Api.Modules.UserManagement.Models;

public enum ProfileUpdateStatus
{
    Success,
    NotFound,
    ValidationFailed
}

public sealed record ProfileUpdateResponse(
    bool Success,
    string Message,
    ProfileViewResponse? Profile = null,
    IReadOnlyDictionary<string, string[]>? Errors = null
);

public sealed record ProfileUpdateResult(
    ProfileUpdateStatus Status,
    ProfileUpdateResponse Response
);
