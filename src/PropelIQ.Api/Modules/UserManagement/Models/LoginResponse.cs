namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record LoginResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    DateTime AccessTokenExpiresAtUtc,
    string Role);
