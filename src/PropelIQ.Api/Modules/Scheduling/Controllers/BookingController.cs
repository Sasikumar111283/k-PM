using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Scheduling.Models;
using PropelIQ.Api.Modules.Scheduling.Services;

namespace PropelIQ.Api.Modules.Scheduling.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/bookings")]
public sealed class BookingController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost("confirm")]
    [ProducesResponseType<BookingConfirmResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<BookingConfirmResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<BookingConfirmResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<BookingConfirmResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Confirm(
        [FromBody] BookingConfirmRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "BOOKING_VALIDATION_FAILED",
                message = "Please review booking details and try again.",
                errors = ModelState,
            });
        }

        var patientId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        var result = await _bookingService.ConfirmBookingAsync(patientId, request, cancellationToken);

        return result.Code switch
        {
            "BOOKING_CONFIRMED" => Ok(result),
            "SLOT_JUST_TAKEN" => Conflict(result),
            "SLOT_NOT_FOUND" => NotFound(result),
            "PREFERRED_SLOT_NOT_FOUND" => UnprocessableEntity(result),
            _ => UnprocessableEntity(result),
        };
    }
}
