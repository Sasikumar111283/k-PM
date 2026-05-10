using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Scheduling.Models;
using PropelIQ.Api.Modules.Scheduling.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace PropelIQ.Api.Modules.Scheduling.Controllers;

[ApiController]
[Authorize(Roles = "Staff,Admin")]
[Route("api/v1/appointments")]
public sealed class AppointmentController : ControllerBase
{
    private readonly IAppointmentDetailService _appointmentDetailService;
    private readonly IAppointmentArrivalService _appointmentArrivalService;

    public AppointmentController(
        IAppointmentDetailService appointmentDetailService,
        IAppointmentArrivalService appointmentArrivalService)
    {
        _appointmentDetailService = appointmentDetailService;
        _appointmentArrivalService = appointmentArrivalService;
    }

    private string? CurrentStaffUserId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Staff";

    private string SourceIpAddress => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpGet("{appointmentId:guid}")]
    [ProducesResponseType<AppointmentDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid appointmentId, CancellationToken cancellationToken)
    {
        var appointment = await _appointmentDetailService.GetForStaffAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return NotFound(new
            {
                code = "APPOINTMENT_NOT_FOUND",
                message = "Appointment was not found.",
            });
        }

        return Ok(appointment);
    }

    [HttpPatch("{appointmentId:guid}/arrive")]
    [Authorize(Roles = "Staff")]
    [ProducesResponseType<MarkAppointmentArrivedResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MarkAppointmentArrivedResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MarkAppointmentArrivedResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<MarkAppointmentArrivedResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> MarkArrived(
        Guid appointmentId,
        [FromBody] MarkAppointmentArrivedRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentStaffUserId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "ARRIVAL_VALIDATION_FAILED",
                message = "Please review arrival details and try again.",
                errors = ModelState,
            });
        }

        var result = await _appointmentArrivalService.MarkArrivedAsync(
            CurrentStaffUserId,
            CurrentRole,
            SourceIpAddress,
            appointmentId,
            request,
            cancellationToken);

        return result.Code switch
        {
            "APPOINTMENT_ARRIVED" => Ok(result),
            "APPOINTMENT_ALREADY_ARRIVED" => Ok(result),
            "APPOINTMENT_NOT_FOUND" => NotFound(result),
            "ARRIVAL_RETRY_REQUIRED" => Conflict(result),
            _ => UnprocessableEntity(result),
        };
    }
}