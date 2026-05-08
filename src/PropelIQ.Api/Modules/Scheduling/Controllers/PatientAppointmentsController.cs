using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Scheduling.Models;
using PropelIQ.Api.Modules.Scheduling.Services;

namespace PropelIQ.Api.Modules.Scheduling.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/patient/appointments")]
public sealed class PatientAppointmentsController : ControllerBase
{
    private readonly IAppointmentLifecycleService _appointmentLifecycleService;

    public PatientAppointmentsController(IAppointmentLifecycleService appointmentLifecycleService)
    {
        _appointmentLifecycleService = appointmentLifecycleService;
    }

    private string? CurrentPatientId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Patient";

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("{appointmentId:guid}/cancel")]
    [ProducesResponseType<CancelAppointmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<CancelAppointmentResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<CancelAppointmentResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<CancelAppointmentResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Cancel(
        Guid appointmentId,
        [FromBody] CancelAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentPatientId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "CANCEL_VALIDATION_FAILED",
                message = "Please confirm cancellation before continuing.",
                errors = ModelState,
            });
        }

        var result = await _appointmentLifecycleService.CancelAsync(
            CurrentPatientId,
            CurrentRole,
            ClientIp,
            appointmentId,
            request,
            cancellationToken);

        return result.Code switch
        {
            "APPOINTMENT_CANCELLED" => Ok(result),
            "APPOINTMENT_NOT_FOUND" => NotFound(result),
            "APPOINTMENT_ARRIVED_BLOCKED" => Conflict(result),
            "CANCELLATION_RETRY_REQUIRED" => Conflict(result),
            _ => UnprocessableEntity(result),
        };
    }

    [HttpGet("{appointmentId:guid}/reschedule-context")]
    [ProducesResponseType<RescheduleContextResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRescheduleContext(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentPatientId))
        {
            return Unauthorized();
        }

        var context = await _appointmentLifecycleService.GetRescheduleContextAsync(
            CurrentPatientId,
            appointmentId,
            cancellationToken);

        if (context is null)
        {
            return NotFound(new
            {
                code = "APPOINTMENT_NOT_FOUND",
                message = "Appointment was not found.",
            });
        }

        return Ok(context);
    }

    [HttpPost("{appointmentId:guid}/reschedule")]
    [ProducesResponseType<RescheduleAppointmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<RescheduleAppointmentResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<RescheduleAppointmentResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<RescheduleAppointmentResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Reschedule(
        Guid appointmentId,
        [FromBody] RescheduleAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentPatientId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "RESCHEDULE_VALIDATION_FAILED",
                message = "Please review reschedule details and try again.",
                errors = ModelState,
            });
        }

        var result = await _appointmentLifecycleService.RescheduleAsync(
            CurrentPatientId,
            CurrentRole,
            ClientIp,
            appointmentId,
            request,
            cancellationToken);

        return result.Code switch
        {
            "APPOINTMENT_RESCHEDULED" => Ok(result),
            "APPOINTMENT_NOT_FOUND" => NotFound(result),
            "SLOT_NOT_FOUND" => NotFound(result),
            "SLOT_JUST_TAKEN" => Conflict(result),
            "APPOINTMENT_ARRIVED_BLOCKED" => Conflict(result),
            "RESCHEDULE_RETRY_REQUIRED" => Conflict(result),
            _ => UnprocessableEntity(result),
        };
    }
}