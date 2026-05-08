namespace PropelIQ.Api.Modules.CalendarSync.Models;

public sealed record CalendarConnectionDto(
    string Provider,
    bool IsAuthorized,
    bool IsRevoked,
    DateTime? LastAuthorizedAtUtc,
    DateTime? AccessTokenExpiresAtUtc,
    DateTime? LastFailureAtUtc,
    string? LastFailureCode);

public sealed record CalendarAuthorizationStartResponse(
    string Provider,
    string AuthorizationUrl,
    DateTime StateExpiresAtUtc);

public sealed record CalendarAuthorizationCallbackResponse(
    bool Success,
    string Code,
    string Message,
    string Provider,
    string? RedirectUrl);
