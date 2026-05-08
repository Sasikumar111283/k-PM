using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.CalendarSync.Models;
using PropelIQ.Api.Modules.CalendarSync.Services;

namespace PropelIQ.Api.Modules.CalendarSync.Controllers;

[ApiController]
[Route("api/v1/calendar/auth")]
public sealed class CalendarAuthController : ControllerBase
{
    private readonly ICalendarSyncService _calendarSyncService;

    public CalendarAuthController(ICalendarSyncService calendarSyncService)
    {
        _calendarSyncService = calendarSyncService;
    }

    [Authorize(Roles = "Patient")]
    [HttpGet("connections")]
    [ProducesResponseType<IReadOnlyList<CalendarConnectionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetConnections(CancellationToken cancellationToken)
    {
        var patientId = CurrentPatientId;
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        var connections = await _calendarSyncService.GetConnectionsAsync(patientId, cancellationToken);
        return Ok(connections);
    }

    [Authorize(Roles = "Patient")]
    [HttpGet("{provider}/start")]
    [ProducesResponseType<CalendarAuthorizationStartResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> StartAuthorization(
        string provider,
        [FromQuery] string? returnUrl,
        CancellationToken cancellationToken)
    {
        var patientId = CurrentPatientId;
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        if (!_calendarSyncService.TryParseProvider(provider, out var parsedProvider))
        {
            return BadRequest(new
            {
                code = "CALENDAR_PROVIDER_UNSUPPORTED",
                message = "Supported providers are Google and Microsoft.",
            });
        }

        var response = await _calendarSyncService.BeginAuthorizationAsync(
            patientId,
            parsedProvider,
            returnUrl,
            cancellationToken);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("{provider}/callback")]
    [ProducesResponseType<CalendarAuthorizationCallbackResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Callback(
        string provider,
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken cancellationToken)
    {
        if (!_calendarSyncService.TryParseProvider(provider, out var parsedProvider))
        {
            return BadRequest(new
            {
                code = "CALENDAR_PROVIDER_UNSUPPORTED",
                message = "Supported providers are Google and Microsoft.",
            });
        }

        if (string.IsNullOrWhiteSpace(state))
        {
            return BadRequest(new
            {
                code = "CALENDAR_AUTH_STATE_MISSING",
                message = "Calendar authorization state is missing.",
            });
        }

        if (!string.IsNullOrWhiteSpace(error))
        {
            var denied = new CalendarAuthorizationCallbackResponse(
                Success: false,
                Code: "CALENDAR_AUTH_DENIED",
                Message: "Calendar authorization was denied by provider.",
                Provider: parsedProvider.ToString(),
                RedirectUrl: null);
            return Ok(denied);
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new
            {
                code = "CALENDAR_AUTH_CODE_MISSING",
                message = "Calendar authorization code is missing.",
            });
        }

        var result = await _calendarSyncService.CompleteAuthorizationAsync(
            parsedProvider,
            code,
            state,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(result.RedirectUrl))
        {
            return Redirect(result.RedirectUrl);
        }

        return Ok(result);
    }

    private string? CurrentPatientId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
}
