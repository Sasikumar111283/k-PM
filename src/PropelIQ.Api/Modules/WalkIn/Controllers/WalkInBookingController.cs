using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.WalkIn.Contracts;
using PropelIQ.Api.Modules.WalkIn.Queries;
using PropelIQ.Api.Modules.WalkIn.Services;

namespace PropelIQ.Api.Modules.WalkIn.Controllers;

[ApiController]
[Authorize(Roles = "Staff")]
[Route("api/v1/appointments/walkin")]
public sealed class WalkInBookingController : ControllerBase
{
    private readonly IWalkInBookingService _walkInBookingService;
    private readonly ISearchWalkInPatientMatchesQuery _searchWalkInPatientMatchesQuery;

    public WalkInBookingController(
        IWalkInBookingService walkInBookingService,
        ISearchWalkInPatientMatchesQuery searchWalkInPatientMatchesQuery)
    {
        _walkInBookingService = walkInBookingService;
        _searchWalkInPatientMatchesQuery = searchWalkInPatientMatchesQuery;
    }

    [HttpPost]
    [ProducesResponseType<CreateWalkInBookingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<CreateWalkInBookingResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateWalkInBookingRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "WALKIN_VALIDATION_FAILED",
                message = "Please review walk-in booking details and try again.",
                errors = ModelState,
            });
        }

        var actorUserId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            return Unauthorized();
        }

        var actorRole = User.FindFirstValue(ClaimTypes.Role) ?? "Staff";
        var sourceIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var result = await _walkInBookingService.CreateAsync(
            actorUserId,
            actorRole,
            sourceIp,
            request,
            cancellationToken);

        if (!result.Success)
        {
            return UnprocessableEntity(result);
        }

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("patient-matches")]
    [ProducesResponseType<IReadOnlyList<WalkInPatientMatchResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchPatientMatches(
        [FromQuery] string? name,
        [FromQuery] string? phone,
        CancellationToken cancellationToken)
    {
        var matches = await _searchWalkInPatientMatchesQuery.ExecuteAsync(name, phone, cancellationToken);
        return Ok(matches);
    }
}
