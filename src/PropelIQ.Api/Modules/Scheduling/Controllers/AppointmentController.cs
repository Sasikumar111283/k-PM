using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Scheduling.Models;
using PropelIQ.Api.Modules.Scheduling.Services;

namespace PropelIQ.Api.Modules.Scheduling.Controllers;

[ApiController]
[Authorize(Roles = "Staff,Admin")]
[Route("api/v1/appointments")]
public sealed class AppointmentController : ControllerBase
{
    private readonly IAppointmentDetailService _appointmentDetailService;

    public AppointmentController(IAppointmentDetailService appointmentDetailService)
    {
        _appointmentDetailService = appointmentDetailService;
    }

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
}