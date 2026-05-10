using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.CalendarSync.Jobs;
using PropelIQ.Api.Modules.CalendarSync.Models;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.CalendarSync.Services;

public interface ICalendarSyncService
{
    Task<IReadOnlyList<CalendarConnectionDto>> GetConnectionsAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<CalendarAuthorizationStartResponse> BeginAuthorizationAsync(
        string patientId,
        CalendarProvider provider,
        string? returnUrl,
        CancellationToken cancellationToken = default);

    Task<CalendarAuthorizationCallbackResponse> CompleteAuthorizationAsync(
        CalendarProvider provider,
        string code,
        string state,
        CancellationToken cancellationToken = default);

    Task QueueSyncForAppointmentAsync(
        Guid appointmentId,
        string trigger,
        CancellationToken cancellationToken = default);

    Task QueueReassignedSyncAsync(
        Guid previousAppointmentId,
        Guid updatedAppointmentId,
        string trigger,
        CancellationToken cancellationToken = default);

    Task ExecuteSyncAsync(Guid appointmentId, string trigger, CancellationToken cancellationToken = default);

    bool TryParseProvider(string raw, out CalendarProvider provider);
}

public sealed class CalendarSyncService : ICalendarSyncService
{
    private const string GoogleApiBaseUrl = "https://www.googleapis.com/calendar/v3";
    private const string MicrosoftGraphApiBaseUrl = "https://graph.microsoft.com/v1.0";

    private readonly PropelIQDbContext _dbContext;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICalendarAuthStateService _calendarAuthStateService;
    private readonly CalendarSyncOptions _options;
    private readonly ILogger<CalendarSyncService> _logger;

    public CalendarSyncService(
        PropelIQDbContext dbContext,
        IBackgroundJobClient backgroundJobClient,
        IHttpClientFactory httpClientFactory,
        ICalendarAuthStateService calendarAuthStateService,
        IOptions<CalendarSyncOptions> options,
        ILogger<CalendarSyncService> logger)
    {
        _dbContext = dbContext;
        _backgroundJobClient = backgroundJobClient;
        _httpClientFactory = httpClientFactory;
        _calendarAuthStateService = calendarAuthStateService;
        _options = options.Value;
        _logger = logger;
    }

    public bool TryParseProvider(string raw, out CalendarProvider provider)
    {
        var normalized = raw.Trim().ToLowerInvariant();

        provider = normalized switch
        {
            "google" => CalendarProvider.Google,
            "microsoft" => CalendarProvider.Microsoft,
            "outlook" => CalendarProvider.Microsoft,
            _ => default,
        };

        return normalized is "google" or "microsoft" or "outlook";
    }

    public async Task<IReadOnlyList<CalendarConnectionDto>> GetConnectionsAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        var connections = await _dbContext.CalendarConnections
            .AsNoTracking()
            .Where(x => x.PatientId == patientId)
            .OrderBy(x => x.Provider)
            .ToListAsync(cancellationToken);

        return connections.Select(MapToDto).ToList();
    }

    public async Task<CalendarAuthorizationStartResponse> BeginAuthorizationAsync(
        string patientId,
        CalendarProvider provider,
        string? returnUrl,
        CancellationToken cancellationToken = default)
    {
        var ttl = TimeSpan.FromMinutes(Math.Clamp(_options.OAuthStateExpiryMinutes, 3, 30));
        var stateRecord = await _calendarAuthStateService.CreateAsync(
            patientId,
            provider,
            returnUrl,
            ttl,
            cancellationToken);

        var authorizationUrl = BuildAuthorizationUrl(provider, stateRecord.State);

        return new CalendarAuthorizationStartResponse(
            Provider: provider.ToString(),
            AuthorizationUrl: authorizationUrl,
            StateExpiresAtUtc: stateRecord.ExpiresAtUtc);
    }

    public async Task<CalendarAuthorizationCallbackResponse> CompleteAuthorizationAsync(
        CalendarProvider provider,
        string code,
        string state,
        CancellationToken cancellationToken = default)
    {
        var stateRecord = await _calendarAuthStateService.ConsumeAsync(state, cancellationToken);

        if (stateRecord is null || stateRecord.Provider != provider)
        {
            return new CalendarAuthorizationCallbackResponse(
                Success: false,
                Code: "CALENDAR_AUTH_STATE_INVALID",
                Message: "Calendar authorization state is invalid or expired.",
                Provider: provider.ToString(),
                RedirectUrl: null);
        }

        var tokenResponse = await ExchangeAuthorizationCodeAsync(provider, code, cancellationToken);
        if (!tokenResponse.Success)
        {
            return new CalendarAuthorizationCallbackResponse(
                Success: false,
                Code: tokenResponse.Code,
                Message: tokenResponse.Message,
                Provider: provider.ToString(),
                RedirectUrl: BuildRedirectUrl(stateRecord.ReturnUrl, tokenResponse.Code, tokenResponse.Message, provider));
        }

        var connection = await _dbContext.CalendarConnections
            .FirstOrDefaultAsync(
                x => x.PatientId == stateRecord.PatientId && x.Provider == provider,
                cancellationToken);

        if (connection is null)
        {
            connection = new CalendarConnection
            {
                ConnectionId = Guid.NewGuid(),
                PatientId = stateRecord.PatientId,
                Provider = provider,
                AccessToken = tokenResponse.AccessToken!,
                RefreshToken = tokenResponse.RefreshToken,
                AccessTokenExpiresAtUtc = tokenResponse.ExpiresAtUtc,
                IsRevoked = false,
                LastAuthorizedAtUtc = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
                LastFailureAtUtc = null,
                LastFailureCode = null,
            };

            _dbContext.CalendarConnections.Add(connection);
        }
        else
        {
            connection.AccessToken = tokenResponse.AccessToken!;
            connection.RefreshToken = tokenResponse.RefreshToken ?? connection.RefreshToken;
            connection.AccessTokenExpiresAtUtc = tokenResponse.ExpiresAtUtc;
            connection.LastAuthorizedAtUtc = DateTime.UtcNow;
            connection.IsRevoked = false;
            connection.LastFailureAtUtc = null;
            connection.LastFailureCode = null;
            connection.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CalendarAuthorizationCallbackResponse(
            Success: true,
            Code: "CALENDAR_AUTHORIZED",
            Message: "Calendar authorization completed successfully.",
            Provider: provider.ToString(),
            RedirectUrl: BuildRedirectUrl(stateRecord.ReturnUrl, "CALENDAR_AUTHORIZED", "Calendar authorization completed successfully.", provider));
    }

    public Task QueueSyncForAppointmentAsync(
        Guid appointmentId,
        string trigger,
        CancellationToken cancellationToken = default)
    {
        _backgroundJobClient.Enqueue<ICalendarSyncJob>(
            job => job.ExecuteAsync(appointmentId, trigger, CancellationToken.None));

        return Task.CompletedTask;
    }

    public async Task QueueReassignedSyncAsync(
        Guid previousAppointmentId,
        Guid updatedAppointmentId,
        string trigger,
        CancellationToken cancellationToken = default)
    {
        var previousReferences = await _dbContext.CalendarEventReferences
            .Where(x => x.AppointmentId == previousAppointmentId)
            .ToListAsync(cancellationToken);

        if (previousReferences.Count > 0)
        {
            var existingProviders = await _dbContext.CalendarEventReferences
                .Where(x => x.AppointmentId == updatedAppointmentId)
                .Select(x => x.Provider)
                .ToListAsync(cancellationToken);

            var existingProviderSet = existingProviders.ToHashSet();

            foreach (var reference in previousReferences)
            {
                if (existingProviderSet.Contains(reference.Provider))
                {
                    _dbContext.CalendarEventReferences.Remove(reference);
                    continue;
                }

                reference.AppointmentId = updatedAppointmentId;
                reference.UpdatedAtUtc = DateTime.UtcNow;
                reference.LastSyncStatus = "PendingUpdate";
                reference.LastSyncError = null;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await QueueSyncForAppointmentAsync(updatedAppointmentId, trigger, cancellationToken);
    }

    public async Task ExecuteSyncAsync(Guid appointmentId, string trigger, CancellationToken cancellationToken = default)
    {
        var appointment = await _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            _logger.LogWarning(
                "Calendar sync skipped because appointment {AppointmentId} no longer exists.",
                appointmentId);
            return;
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            _logger.LogWarning(
                "Calendar sync skipped for appointment {AppointmentId} because status is {Status}.",
                appointmentId,
                appointment.Status);
            return;
        }

        var connections = await _dbContext.CalendarConnections
            .Where(x => x.PatientId == appointment.PatientId)
            .Where(x => !x.IsRevoked)
            .ToListAsync(cancellationToken);

        if (connections.Count == 0)
        {
            _logger.LogInformation(
                "Calendar sync skipped for appointment {AppointmentId} because no active calendar authorization exists for patient {PatientId}.",
                appointmentId,
                appointment.PatientId);
            return;
        }

        foreach (var connection in connections)
        {
            try
            {
                await SyncConnectionAsync(connection, appointment, trigger, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Calendar sync failed for appointment {AppointmentId} on provider {Provider}. Booking flow remains unaffected.",
                    appointmentId,
                    connection.Provider);
            }
        }
    }

    private static CalendarConnectionDto MapToDto(CalendarConnection connection)
    {
        return new CalendarConnectionDto(
            Provider: connection.Provider.ToString(),
            IsAuthorized: !connection.IsRevoked,
            IsRevoked: connection.IsRevoked,
            LastAuthorizedAtUtc: connection.LastAuthorizedAtUtc,
            AccessTokenExpiresAtUtc: connection.AccessTokenExpiresAtUtc,
            LastFailureAtUtc: connection.LastFailureAtUtc,
            LastFailureCode: connection.LastFailureCode);
    }

    private async Task SyncConnectionAsync(
        CalendarConnection connection,
        Appointment appointment,
        string trigger,
        CancellationToken cancellationToken)
    {
        var reference = await _dbContext.CalendarEventReferences
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointment.AppointmentId && x.Provider == connection.Provider,
                cancellationToken);

        var token = await EnsureAccessTokenAsync(connection, cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        var requestBody = connection.Provider == CalendarProvider.Google
            ? BuildGoogleEventPayload(appointment)
            : BuildMicrosoftEventPayload(appointment);

        var eventId = reference?.ExternalEventId;
        var syncMode = reference is null ? "create" : "update";

        var result = await SendCalendarEventRequestAsync(
            provider: connection.Provider,
            accessToken: token,
            body: requestBody,
            eventId: eventId,
            cancellationToken: cancellationToken);

        if (!result.Success)
        {
            connection.LastFailureAtUtc = DateTime.UtcNow;
            connection.LastFailureCode = result.Code;

            if (result.IsAuthorizationFailure)
            {
                connection.IsRevoked = true;
                connection.UpdatedAtUtc = DateTime.UtcNow;

                _logger.LogWarning(
                    "Calendar authorization revoked or invalid for patient {PatientId}, provider {Provider}. Further sync attempts are disabled until reauthorization.",
                    connection.PatientId,
                    connection.Provider);
            }
            else
            {
                _logger.LogWarning(
                    "Calendar sync ({Mode}) failed for appointment {AppointmentId} on provider {Provider}. Code {Code}. Trigger {Trigger}.",
                    syncMode,
                    appointment.AppointmentId,
                    connection.Provider,
                    result.Code,
                    trigger);
            }

            if (reference is not null)
            {
                reference.LastSyncStatus = "Failed";
                reference.LastSyncError = result.Code;
                reference.UpdatedAtUtc = DateTime.UtcNow;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (reference is null)
        {
            reference = new CalendarEventReference
            {
                EventReferenceId = Guid.NewGuid(),
                AppointmentId = appointment.AppointmentId,
                Provider = connection.Provider,
                ExternalEventId = result.EventId!,
                ExternalCalendarId = "primary",
                LastSyncedAtUtc = DateTime.UtcNow,
                LastSyncStatus = "Synced",
                LastSyncError = null,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
            };

            _dbContext.CalendarEventReferences.Add(reference);
        }
        else
        {
            reference.ExternalEventId = result.EventId!;
            reference.LastSyncedAtUtc = DateTime.UtcNow;
            reference.LastSyncStatus = "Synced";
            reference.LastSyncError = null;
            reference.UpdatedAtUtc = DateTime.UtcNow;
        }

        connection.LastFailureAtUtc = null;
        connection.LastFailureCode = null;
        connection.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<string?> EnsureAccessTokenAsync(
        CalendarConnection connection,
        CancellationToken cancellationToken)
    {
        var expiresAt = connection.AccessTokenExpiresAtUtc;
        if (expiresAt is null || expiresAt > DateTime.UtcNow.AddMinutes(1))
        {
            return connection.AccessToken;
        }

        if (string.IsNullOrWhiteSpace(connection.RefreshToken))
        {
            connection.IsRevoked = true;
            connection.LastFailureAtUtc = DateTime.UtcNow;
            connection.LastFailureCode = "REFRESH_TOKEN_MISSING";
            connection.UpdatedAtUtc = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }

        var refreshed = await RefreshAccessTokenAsync(connection, cancellationToken);
        if (!refreshed.Success)
        {
            connection.LastFailureAtUtc = DateTime.UtcNow;
            connection.LastFailureCode = refreshed.Code;
            connection.UpdatedAtUtc = DateTime.UtcNow;

            if (refreshed.IsAuthorizationFailure)
            {
                connection.IsRevoked = true;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }

        connection.AccessToken = refreshed.AccessToken!;
        connection.RefreshToken = refreshed.RefreshToken ?? connection.RefreshToken;
        connection.AccessTokenExpiresAtUtc = refreshed.ExpiresAtUtc;
        connection.LastFailureAtUtc = null;
        connection.LastFailureCode = null;
        connection.IsRevoked = false;
        connection.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return connection.AccessToken;
    }

    private async Task<TokenResponse> RefreshAccessTokenAsync(
        CalendarConnection connection,
        CancellationToken cancellationToken)
    {
        var providerOptions = GetProviderOptions(connection.Provider);
        if (string.IsNullOrWhiteSpace(providerOptions.TokenEndpoint)
            || string.IsNullOrWhiteSpace(providerOptions.ClientId)
            || string.IsNullOrWhiteSpace(providerOptions.ClientSecret)
            || string.IsNullOrWhiteSpace(connection.RefreshToken))
        {
            return TokenResponse.Fail("CALENDAR_REFRESH_CONFIG_MISSING");
        }

        var formValues = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = connection.RefreshToken,
            ["client_id"] = providerOptions.ClientId,
            ["client_secret"] = providerOptions.ClientSecret,
        };

        if (!string.IsNullOrWhiteSpace(providerOptions.RedirectUri))
        {
            formValues["redirect_uri"] = providerOptions.RedirectUri;
        }

        return await SendTokenRequestAsync(providerOptions.TokenEndpoint, formValues, cancellationToken);
    }

    private async Task<TokenResponse> ExchangeAuthorizationCodeAsync(
        CalendarProvider provider,
        string code,
        CancellationToken cancellationToken)
    {
        var providerOptions = GetProviderOptions(provider);
        if (string.IsNullOrWhiteSpace(providerOptions.TokenEndpoint)
            || string.IsNullOrWhiteSpace(providerOptions.ClientId)
            || string.IsNullOrWhiteSpace(providerOptions.ClientSecret)
            || string.IsNullOrWhiteSpace(providerOptions.RedirectUri))
        {
            return TokenResponse.Fail("CALENDAR_OAUTH_CONFIG_MISSING");
        }

        var formValues = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = providerOptions.ClientId,
            ["client_secret"] = providerOptions.ClientSecret,
            ["redirect_uri"] = providerOptions.RedirectUri,
        };

        if (provider == CalendarProvider.Microsoft)
        {
            formValues["scope"] = string.Join(' ', providerOptions.Scopes);
        }

        return await SendTokenRequestAsync(providerOptions.TokenEndpoint, formValues, cancellationToken);
    }

    private async Task<TokenResponse> SendTokenRequestAsync(
        string tokenEndpoint,
        IReadOnlyDictionary<string, string> formValues,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
        {
            Content = new FormUrlEncodedContent(formValues),
        };

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);

        using var response = await client.SendAsync(request, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var code = ParseErrorCode(payload)
                ?? $"CALENDAR_TOKEN_EXCHANGE_FAILED_{(int)response.StatusCode}";
            var authFailure = response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized;
            return TokenResponse.Fail(code, authFailure);
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            if (!root.TryGetProperty("access_token", out var accessTokenElement))
            {
                return TokenResponse.Fail("CALENDAR_TOKEN_MISSING_ACCESS_TOKEN");
            }

            var accessToken = accessTokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return TokenResponse.Fail("CALENDAR_TOKEN_EMPTY_ACCESS_TOKEN");
            }

            var refreshToken = root.TryGetProperty("refresh_token", out var refreshTokenElement)
                ? refreshTokenElement.GetString()
                : null;

            var expiresInSeconds = root.TryGetProperty("expires_in", out var expiresInElement)
                && expiresInElement.TryGetInt32(out var parsedExpiresIn)
                ? parsedExpiresIn
                : 3600;

            return TokenResponse.Ok(
                accessToken,
                refreshToken,
                DateTime.UtcNow.AddSeconds(Math.Clamp(expiresInSeconds, 60, 86400)));
        }
        catch (JsonException)
        {
            return TokenResponse.Fail("CALENDAR_TOKEN_PARSE_FAILED");
        }
    }

    private async Task<CalendarApiResult> SendCalendarEventRequestAsync(
        CalendarProvider provider,
        string accessToken,
        object body,
        string? eventId,
        CancellationToken cancellationToken)
    {
        var (method, url) = BuildCalendarRequest(provider, eventId);

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);

        using var request = new HttpRequestMessage(method, url)
        {
            Content = JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await client.SendAsync(request, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorCode = ParseErrorCode(payload)
                ?? $"CALENDAR_API_FAILED_{(int)response.StatusCode}";
            var isAuthFailure = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
            return CalendarApiResult.Fail(errorCode, isAuthFailure);
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            var parsedEventId = provider switch
            {
                CalendarProvider.Google => root.GetProperty("id").GetString(),
                CalendarProvider.Microsoft => root.GetProperty("id").GetString(),
                _ => null,
            };

            if (string.IsNullOrWhiteSpace(parsedEventId))
            {
                return CalendarApiResult.Fail("CALENDAR_API_EVENT_ID_MISSING", false);
            }

            return CalendarApiResult.Ok(parsedEventId);
        }
        catch (Exception)
        {
            return CalendarApiResult.Fail("CALENDAR_API_RESPONSE_PARSE_FAILED", false);
        }
    }

    private (HttpMethod Method, string Url) BuildCalendarRequest(CalendarProvider provider, string? eventId)
    {
        var isUpdate = !string.IsNullOrWhiteSpace(eventId);

        return provider switch
        {
            CalendarProvider.Google => (
                isUpdate ? HttpMethod.Put : HttpMethod.Post,
                isUpdate
                    ? $"{GoogleApiBaseUrl}/calendars/primary/events/{Uri.EscapeDataString(eventId!)}"
                    : $"{GoogleApiBaseUrl}/calendars/primary/events"),
            CalendarProvider.Microsoft => (
                isUpdate ? HttpMethod.Patch : HttpMethod.Post,
                isUpdate
                    ? $"{MicrosoftGraphApiBaseUrl}/me/events/{Uri.EscapeDataString(eventId!)}"
                    : $"{MicrosoftGraphApiBaseUrl}/me/events"),
            _ => throw new InvalidOperationException("Unsupported calendar provider."),
        };
    }

    private object BuildGoogleEventPayload(Appointment appointment)
    {
        var startUtc = DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(appointment.Slot.EndDateTime, DateTimeKind.Utc);

        return new
        {
            summary = $"Appointment - {appointment.AppointmentType}",
            description = BuildEventDescription(appointment),
            location = _options.LocationPlaceholder,
            start = new
            {
                dateTime = startUtc.ToString("O"),
                timeZone = "UTC",
            },
            end = new
            {
                dateTime = endUtc.ToString("O"),
                timeZone = "UTC",
            },
        };
    }

    private object BuildMicrosoftEventPayload(Appointment appointment)
    {
        var startUtc = DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(appointment.Slot.EndDateTime, DateTimeKind.Utc);

        return new
        {
            subject = $"Appointment - {appointment.AppointmentType}",
            body = new
            {
                contentType = "Text",
                content = BuildEventDescription(appointment),
            },
            location = new
            {
                displayName = _options.LocationPlaceholder,
            },
            start = new
            {
                dateTime = startUtc.ToString("yyyy-MM-ddTHH:mm:ss"),
                timeZone = "UTC",
            },
            end = new
            {
                dateTime = endUtc.ToString("yyyy-MM-ddTHH:mm:ss"),
                timeZone = "UTC",
            },
        };
    }

    private string BuildEventDescription(Appointment appointment)
    {
        var cancellationLink = BuildCancellationLink(appointment.AppointmentId);
        var builder = new StringBuilder();
        builder.AppendLine($"Appointment type: {appointment.AppointmentType}");
        builder.AppendLine($"Appointment ID: {appointment.AppointmentId}");
        builder.AppendLine($"Cancellation link: {cancellationLink}");
        return builder.ToString().Trim();
    }

    private string BuildCancellationLink(Guid appointmentId)
    {
        var baseUrl = (_options.FrontendBaseUrl ?? string.Empty).TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "https://app.propeliq.com";
        }

        return $"{baseUrl}/api/v1/patient/appointments/{Uri.EscapeDataString(appointmentId.ToString())}/cancel";
    }

    private string BuildAuthorizationUrl(CalendarProvider provider, string state)
    {
        var options = GetProviderOptions(provider);

        if (string.IsNullOrWhiteSpace(options.AuthorizationEndpoint)
            || string.IsNullOrWhiteSpace(options.ClientId)
            || string.IsNullOrWhiteSpace(options.RedirectUri)
            || options.Scopes.Length == 0)
        {
            throw new InvalidOperationException($"Calendar OAuth configuration is missing for provider {provider}.");
        }

        var queryParams = new Dictionary<string, string>
        {
            ["client_id"] = options.ClientId,
            ["redirect_uri"] = options.RedirectUri,
            ["response_type"] = "code",
            ["state"] = state,
            ["scope"] = string.Join(' ', options.Scopes),
        };

        if (provider == CalendarProvider.Google)
        {
            queryParams["access_type"] = "offline";
            queryParams["prompt"] = "consent";
            queryParams["include_granted_scopes"] = "true";
        }

        var query = string.Join(
            '&',
            queryParams.Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}"));

        return $"{options.AuthorizationEndpoint}?{query}";
    }

    private CalendarProviderOptions GetProviderOptions(CalendarProvider provider)
    {
        return provider switch
        {
            CalendarProvider.Google => _options.Google,
            CalendarProvider.Microsoft => _options.Microsoft,
            _ => throw new InvalidOperationException("Unsupported calendar provider."),
        };
    }

    private string? BuildRedirectUrl(
        string? returnUrl,
        string code,
        string message,
        CalendarProvider provider)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return null;
        }

        var baseUrl = (_options.FrontendBaseUrl ?? string.Empty).TrimEnd('/');
        if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var absoluteUri))
        {
            if (string.IsNullOrWhiteSpace(baseUrl)
                || !absoluteUri.ToString().StartsWith(baseUrl, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }
        else if (!returnUrl.StartsWith("/", StringComparison.Ordinal) || returnUrl.StartsWith("//", StringComparison.Ordinal))
        {
            return null;
        }

        var safeReturnUrl = Uri.TryCreate(returnUrl, UriKind.Absolute, out var parsedAbsolute)
            ? parsedAbsolute.ToString()
            : $"{baseUrl}{returnUrl}";

        var separator = safeReturnUrl.Contains("?", StringComparison.Ordinal) ? '&' : '?';

        return $"{safeReturnUrl}{separator}provider={Uri.EscapeDataString(provider.ToString())}&code={Uri.EscapeDataString(code)}&message={Uri.EscapeDataString(message)}";
    }

    private static string? ParseErrorCode(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            if (root.TryGetProperty("error", out var errorElement))
            {
                return errorElement.ValueKind switch
                {
                    JsonValueKind.String => errorElement.GetString(),
                    JsonValueKind.Object when errorElement.TryGetProperty("code", out var codeElement)
                        => codeElement.GetString(),
                    _ => null,
                };
            }

            if (root.TryGetProperty("code", out var flatCodeElement))
            {
                return flatCodeElement.GetString();
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private sealed record TokenResponse(
        bool Success,
        string? AccessToken,
        string? RefreshToken,
        DateTime? ExpiresAtUtc,
        string Code,
        bool IsAuthorizationFailure,
        string Message)
    {
        public static TokenResponse Ok(string accessToken, string? refreshToken, DateTime expiresAtUtc)
            => new(
                Success: true,
                AccessToken: accessToken,
                RefreshToken: refreshToken,
                ExpiresAtUtc: expiresAtUtc,
                Code: "CALENDAR_TOKEN_OK",
                IsAuthorizationFailure: false,
                Message: "Calendar token exchange succeeded.");

        public static TokenResponse Fail(string code, bool isAuthorizationFailure = false)
            => new(
                Success: false,
                AccessToken: null,
                RefreshToken: null,
                ExpiresAtUtc: null,
                Code: code,
                IsAuthorizationFailure: isAuthorizationFailure || code.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase),
                Message: "Calendar token exchange failed.");
    }

    private sealed record CalendarApiResult(
        bool Success,
        string? EventId,
        string Code,
        bool IsAuthorizationFailure)
    {
        public static CalendarApiResult Ok(string eventId)
            => new(true, eventId, "CALENDAR_SYNC_OK", false);

        public static CalendarApiResult Fail(string code, bool isAuthorizationFailure)
            => new(false, null, code, isAuthorizationFailure || code.Contains("invalid_token", StringComparison.OrdinalIgnoreCase));
    }
}
