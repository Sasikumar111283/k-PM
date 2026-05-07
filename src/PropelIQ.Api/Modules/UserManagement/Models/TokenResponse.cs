namespace PropelIQ.Api.Modules.UserManagement.Models;

public record TokenResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn  // seconds until access token expires
);
