namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record AdminUserListItemResponse(
    string UserId,
    string Name,
    string Email,
    string Role,
    bool IsActive
);