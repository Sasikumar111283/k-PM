using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.UserManagement.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;

    public ProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    private string? CurrentUserId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Patient";

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpGet]
    [ProducesResponseType<ProfileViewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        var profile = await _profileService.GetByUserIdAsync(CurrentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound(new { error = "Profile not found." });
        }

        return Ok(profile);
    }

    [HttpPut]
    [ProducesResponseType<ProfileUpdateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProfileUpdateResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors
                        .Select(err => string.IsNullOrWhiteSpace(err.ErrorMessage) ? "Invalid value." : err.ErrorMessage)
                        .Distinct()
                        .ToArray(),
                    StringComparer.Ordinal);

            return UnprocessableEntity(new ProfileUpdateResponse(false, "Validation failed.", Errors: errors));
        }

        var result = await _profileService.UpdateAsync(
            CurrentUserId,
            request,
            ClientIp,
            CurrentRole,
            cancellationToken);

        return result.Status switch
        {
            ProfileUpdateStatus.Success => Ok(result.Response),
            ProfileUpdateStatus.ValidationFailed => UnprocessableEntity(result.Response),
            ProfileUpdateStatus.NotFound => NotFound(result.Response),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new ProfileUpdateResponse(false, "An unexpected error occurred."))
        };
    }
}
