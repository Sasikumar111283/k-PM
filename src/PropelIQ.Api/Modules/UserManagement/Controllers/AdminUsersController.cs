using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.UserManagement.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/v1/admin/users")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly IAdminUserLifecycleService _adminUserLifecycleService;

    public AdminUsersController(IAdminUserLifecycleService adminUserLifecycleService)
    {
        _adminUserLifecycleService = adminUserLifecycleService;
    }

    private string? CurrentUserId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Admin";

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await _adminUserLifecycleService.CreateUserAsync(
            request,
            CurrentUserId,
            CurrentRole,
            ClientIp,
            cancellationToken);

        return result.Status switch
        {
            AdminLifecycleStatus.Success => StatusCode(StatusCodes.Status201Created, new
            {
                code = result.Code,
                message = result.Message,
                userId = result.UserId,
                invitationDispatched = result.InvitationDispatched,
            }),
            AdminLifecycleStatus.Conflict => Conflict(new { code = result.Code, message = result.Message }),
            AdminLifecycleStatus.ValidationFailed => UnprocessableEntity(new { code = result.Code, message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { code = "ADMIN_USER_CREATE_ERROR", message = "An unexpected error occurred." }),
        };
    }

    [HttpPut("{userId}/role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateUserRole([FromRoute] string userId, [FromBody] AdminUpdateUserRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await _adminUserLifecycleService.UpdateUserRoleAsync(
            userId,
            request,
            CurrentUserId,
            CurrentRole,
            ClientIp,
            cancellationToken);

        return result.Status switch
        {
            AdminLifecycleStatus.Success => Ok(new { code = result.Code, message = result.Message }),
            AdminLifecycleStatus.NotFound => NotFound(new { code = result.Code, message = result.Message }),
            AdminLifecycleStatus.ValidationFailed => UnprocessableEntity(new { code = result.Code, message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { code = "ADMIN_USER_ROLE_UPDATE_ERROR", message = "An unexpected error occurred." }),
        };
    }

    [HttpPatch("{userId}/deactivate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivateUser([FromRoute] string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        var result = await _adminUserLifecycleService.DeactivateUserAsync(
            userId,
            CurrentUserId,
            CurrentRole,
            ClientIp,
            cancellationToken);

        return result.Status switch
        {
            AdminLifecycleStatus.Success => Ok(new { code = result.Code, message = result.Message }),
            AdminLifecycleStatus.NotFound => NotFound(new { code = result.Code, message = result.Message }),
            AdminLifecycleStatus.Conflict => Conflict(new { code = result.Code, message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { code = "ADMIN_USER_DEACTIVATE_ERROR", message = "An unexpected error occurred." }),
        };
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminUserListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SearchUsers([FromQuery] string? query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        var users = await _adminUserLifecycleService.SearchUsersAsync(query, cancellationToken);
        return Ok(users);
    }
}