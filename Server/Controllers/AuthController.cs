using ClinIQ.Server.Models.Auth;
using ClinIQ.Server.Security;
using ClinIQ.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinIQ.Server.Controllers;

/// <summary>
/// Authentication endpoints: login, refresh, logout.
/// All responses on credential or token failures use generic messages — no
/// field-level disclosure of whether email or password was wrong (AC-2, OWASP A07).
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    // -------------------------------------------------------------------------
    // POST /api/v1/auth/login
    // -------------------------------------------------------------------------

    /// <summary>
    /// Validates credentials and issues a JWT access token (AC-1).
    /// On success the rotating HttpOnly refresh cookie is set in the response.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await _authService.LoginAsync(request, HttpContext);

        if (!result.IsSuccess)
            return Unauthorized(new { message = result.ErrorMessage });

        return Ok(result.Response);
    }

    // -------------------------------------------------------------------------
    // POST /api/v1/auth/refresh
    // -------------------------------------------------------------------------

    /// <summary>
    /// Rotates the refresh token and issues a new JWT access token (AC-3).
    /// Reads the existing refresh token from the HttpOnly cookie; returns 401
    /// when the cookie is absent, expired, or invalid.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh()
    {
        var result = await _authService.RefreshAsync(HttpContext);

        if (!result.IsSuccess)
            return Unauthorized(new { message = "Token refresh failed." });

        return Ok(result.Response);
    }

    // -------------------------------------------------------------------------
    // POST /api/v1/auth/logout
    // -------------------------------------------------------------------------

    /// <summary>
    /// Clears the refresh token cookie and nulls the stored hash in the database.
    /// Requires a valid access token so the user identity is known for audit logging.
    /// </summary>
    [HttpPost("logout")]
    [Authorize(Policy = AuthorizationPolicies.KnownRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _authService.LogoutAsync(HttpContext);
        return NoContent();
    }
}
