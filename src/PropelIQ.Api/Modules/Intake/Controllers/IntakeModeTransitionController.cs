using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Intake.Models;
using PropelIQ.Api.Modules.Intake.Services;

namespace PropelIQ.Api.Modules.Intake.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/intake-transition/{appointmentId:guid}")]
public sealed class IntakeModeTransitionController : ControllerBase
{
    private readonly IIntakeModeTransitionService _intakeModeTransitionService;
    private readonly ILogger<IntakeModeTransitionController> _logger;

    public IntakeModeTransitionController(
        IIntakeModeTransitionService intakeModeTransitionService,
        ILogger<IntakeModeTransitionController> logger)
    {
        _intakeModeTransitionService = intakeModeTransitionService;
        _logger = logger;
    }

    [HttpPost("ai-to-manual")]
    [ProducesResponseType<IntakeModeSnapshotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportAiToManual(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var snapshot = await _intakeModeTransitionService.ExportAiToManualAsync(
                appointmentId,
                patientId,
                cancellationToken);

            return Ok(snapshot);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "AI-to-manual handoff failed for appointment {AppointmentId}.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("manual-to-ai")]
    [ProducesResponseType<IntakeModeSnapshotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportManualToAi(
        Guid appointmentId,
        [FromBody] ManualCarryoverRequest request,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var snapshot = await _intakeModeTransitionService.ExportManualToAiAsync(
                appointmentId,
                patientId,
                request,
                cancellationToken);

            return Ok(snapshot);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Manual-to-AI handoff failed for appointment {AppointmentId}.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("restore")]
    [ProducesResponseType<IntakeModeSnapshotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var snapshot = await _intakeModeTransitionService.RestoreSnapshotAsync(
                appointmentId,
                patientId,
                cancellationToken);

            if (snapshot is null)
            {
                return NotFound(new { code = "SNAPSHOT_NOT_FOUND", message = "No intake snapshot is available." });
            }

            return Ok(snapshot);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Restore snapshot failed for appointment {AppointmentId}.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private string? GetPatientId()
    {
        var handler = new JwtSecurityTokenHandler();
        var token = HttpContext.Request.Headers["Authorization"]
            .ToString()
            .Replace("Bearer ", "");

        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        try
        {
            var jwtToken = handler.ReadJwtToken(token);
            return jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        }
        catch
        {
            return null;
        }
    }
}
