using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PropelIQ.Api.Modules.UserManagement.Controllers;

/// <summary>
/// Development smoke-test endpoints for RBAC validation.
/// GET /api/v1/probe/authenticated — validates any valid JWT (AC-2)
/// GET /api/v1/probe/staff-only   — validates Staff/Admin role enforcement (AC-3)
/// </summary>
[ApiController]
[Route("api/v1/probe")]
public class ProbeController : ControllerBase
{
    [HttpGet("authenticated")]
    [Authorize] // Any valid JWT — Patient, Staff, or Admin
    public IActionResult Authenticated()
        => Ok(new
        {
            message = "Token valid.",
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            role = User.FindFirstValue(ClaimTypes.Role)
        });

    [HttpGet("staff-only")]
    [Authorize(Roles = "Staff,Admin")] // AC-3: Patient JWT → 403 Forbidden
    public IActionResult StaffOnly()
        => Ok(new { message = "Staff access confirmed." });
}
