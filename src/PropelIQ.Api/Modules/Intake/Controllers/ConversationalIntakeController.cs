using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Intake.Models;
using PropelIQ.Api.Modules.Intake.Services;

namespace PropelIQ.Api.Modules.Intake.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/intake/{appointmentId:guid}")]
public sealed class ConversationalIntakeController : ControllerBase
{
    private readonly IConversationalIntakeService _intakeService;
    private readonly ILogger<ConversationalIntakeController> _logger;

    public ConversationalIntakeController(
        IConversationalIntakeService intakeService,
        ILogger<ConversationalIntakeController> logger)
    {
        _intakeService = intakeService;
        _logger = logger;
    }

    /// <summary>
    /// Stage AI extraction candidates into a patient review session.
    /// Creates or replaces the session for the given appointment.
    /// </summary>
    [HttpPost("stage")]
    [ProducesResponseType<ConversationalIntakeSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Stage(
        Guid appointmentId,
        [FromBody] StageIntakeRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return UnprocessableEntity(ModelState);

        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var session = await _intakeService.StageAsync(appointmentId, patientId, request, cancellationToken);
            return Ok(session);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Stage intake: appointment {AppointmentId} not found.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Get the current intake session state for the appointment.
    /// </summary>
    [HttpGet("session")]
    [ProducesResponseType<ConversationalIntakeSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSession(Guid appointmentId, CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var session = await _intakeService.GetSessionAsync(appointmentId, patientId, cancellationToken);
            if (session is null)
                return NotFound(new { code = "SESSION_NOT_FOUND", message = "No active intake session found." });

            return Ok(session);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Apply patient accept / correct / reject decisions to staged intake items.
    /// Rejected items will not be persisted on final submit (AC-3).
    /// </summary>
    [HttpPut("items")]
    [ProducesResponseType<ConversationalIntakeSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ConfirmItems(
        Guid appointmentId,
        [FromBody] ConfirmItemsRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return UnprocessableEntity(ModelState);

        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var session = await _intakeService.ApplyDecisionsAsync(
                appointmentId, patientId, request, cancellationToken);
            return Ok(session);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { code = "SESSION_STATE_CONFLICT", message = ex.Message });
        }
    }

    /// <summary>
    /// Finalize and persist confirmed intake data as an IntakeRecord (Source=AI, IsConfirmedByPatient=true).
    /// Triggers no-show risk recalculation after successful persistence (AC-4).
    /// Idempotent: safe to call multiple times on retry.
    /// </summary>
    [HttpPost("submit")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(Guid appointmentId, CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        var sourceIp = HttpContext.Connection.RemoteIpAddress?.ToString();

        try
        {
            var result = await _intakeService.SubmitAsync(
                appointmentId, patientId, sourceIp, cancellationToken);

            return Ok(new
            {
                intakeId = result.IntakeId,
                wasAlreadyConfirmed = result.WasAlreadyConfirmed,
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { code = "INTAKE_CONFLICT", message = ex.Message });
        }
    }

    /// <summary>
    /// Switch intake to manual mode.
    /// Marks the session as manual_fallback and returns the session so the frontend
    /// can pre-populate the manual form with already-confirmed items (AC-5).
    /// </summary>
    [HttpPost("switch-to-manual")]
    [ProducesResponseType<ConversationalIntakeSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SwitchToManual(Guid appointmentId, CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var session = await _intakeService.SwitchToManualAsync(
                appointmentId, patientId, cancellationToken);

            if (session is null)
                return NotFound(new { code = "SESSION_NOT_FOUND", message = "No active intake session found." });

            return Ok(session);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { code = "INTAKE_CONFLICT", message = ex.Message });
        }
    }

    /// <summary>
    /// Call the AI sidecar with the patient's conversation messages, stage extraction
    /// candidates, and return the extraction result.
    /// The typing indicator should be shown on the frontend before calling this endpoint (UXR-503).
    /// </summary>
    [HttpPost("extract")]
    [ProducesResponseType<ExtractConversationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Extract(
        Guid appointmentId,
        [FromBody] ExtractConversationRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return UnprocessableEntity(ModelState);

        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var result = await _intakeService.ExtractAndStageAsync(
                appointmentId, patientId, request, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Extract intake: appointment {AppointmentId} not found.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // Resolves patient identity from the JWT sub claim (same pattern as BookingController)
    private string? GetPatientId()
        => User.FindFirstValue(JwtRegisteredClaimNames.Sub)
           ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
}
