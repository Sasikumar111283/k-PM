using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Waitlist.Models;
using PropelIQ.Api.Modules.Waitlist.Services;

namespace PropelIQ.Api.Modules.Waitlist.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/waitlist")]
public sealed class WaitlistController : ControllerBase
{
    private readonly IWaitlistService _waitlistService;

    public WaitlistController(IWaitlistService waitlistService)
    {
        _waitlistService = waitlistService;
    }

    [HttpPost]
    [ProducesResponseType<WaitlistEntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Enroll([FromBody] WaitlistEnrollRequest request, CancellationToken cancellationToken)
    {
        var patientId = CurrentPatientId();
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "WAITLIST_VALIDATION_FAILED",
                message = "Please provide a valid waitlist date range.",
                errors = ModelState,
            });
        }

        var response = await _waitlistService.EnrollAsync(patientId, request, cancellationToken);
        return Ok(response);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WaitlistEntryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var patientId = CurrentPatientId();
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        var response = await _waitlistService.ListAsync(patientId, cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{waitlistEntryId:guid}")]
    [ProducesResponseType<WaitlistRemovalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<WaitlistRemovalResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Remove(Guid waitlistEntryId, CancellationToken cancellationToken)
    {
        var patientId = CurrentPatientId();
        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        var response = await _waitlistService.RemoveAsync(patientId, waitlistEntryId, cancellationToken);
        if (!response.Success)
        {
            return NotFound(response);
        }

        return Ok(response);
    }

    private string? CurrentPatientId()
    {
        return User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}