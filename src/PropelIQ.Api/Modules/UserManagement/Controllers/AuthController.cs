using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.UserManagement.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly LoginSessionService _loginSessionService;
    private readonly IPatientRegistrationService _registrationService;
    private readonly IEmailVerificationService _emailVerificationService;

    public AuthController(
        LoginSessionService loginSessionService,
        IPatientRegistrationService registrationService,
        IEmailVerificationService emailVerificationService)
    {
        _loginSessionService = loginSessionService;
        _registrationService = registrationService;
        _emailVerificationService = emailVerificationService;
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
    private string? CurrentTokenJti => User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

    private DateTimeOffset? CurrentTokenExpiryUtc
    {
        get
        {
            var exp = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
            if (string.IsNullOrWhiteSpace(exp) || !long.TryParse(exp, out var unixSeconds))
            {
                return null;
            }

            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        }
    }

    /// <summary>
    /// POST /api/v1/auth/login
    /// Validates credentials and issues a JWT access token + refresh token (AC-1).
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _loginSessionService.LoginAsync(request, ClientIp, cancellationToken);

        return result.Status switch
        {
            LoginAttemptStatus.Success => Ok(result.Response),
            LoginAttemptStatus.InvalidCredentials => Unauthorized(new
            {
                error = result.ErrorMessage,
                code = result.ErrorCode,
            }),
            LoginAttemptStatus.AccountLocked => StatusCode(StatusCodes.Status403Forbidden, new
            {
                error = result.ErrorMessage,
                code = result.ErrorCode,
            }),
            LoginAttemptStatus.UnknownRole => StatusCode(StatusCodes.Status403Forbidden, new
            {
                error = result.ErrorMessage,
                code = result.ErrorCode,
            }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "An unexpected error occurred during login.",
                code = "LOGIN_ERROR",
            }),
        };
    }

    /// <summary>
    /// POST /api/v1/auth/refresh
    /// Validates refresh token, rotates the pair, and invalidates the old token (AC-4).
    /// Detects replay attacks by revoking the entire family on reuse.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        var result = await _loginSessionService.RefreshAsync(request.RefreshToken, ClientIp, cancellationToken);

        return result.Status switch
        {
            RefreshAttemptStatus.Success => Ok(result.Response),
            RefreshAttemptStatus.Unauthorized => Unauthorized(new
            {
                error = result.ErrorMessage,
                code = result.ErrorCode,
            }),
            RefreshAttemptStatus.UnknownRole => StatusCode(StatusCodes.Status403Forbidden, new
            {
                error = result.ErrorMessage,
                code = result.ErrorCode,
            }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "An unexpected error occurred during token refresh.",
                code = "REFRESH_ERROR",
            }),
        };
    }

    /// <summary>
    /// POST /api/v1/auth/session/keep-alive
    /// Rotates the token pair and revokes the current access token to reset session inactivity window (AC-2).
    /// </summary>
    [Authorize]
    [HttpPost("session/keep-alive")]
    public async Task<IActionResult> KeepAlive([FromBody] SessionKeepAliveRequest request, CancellationToken cancellationToken)
    {
        var result = await _loginSessionService.KeepAliveAsync(
            request.RefreshToken,
            CurrentTokenJti,
            CurrentTokenExpiryUtc,
            ClientIp,
            cancellationToken);

        return result.Status switch
        {
            RefreshAttemptStatus.Success => Ok(result.Response),
            RefreshAttemptStatus.Unauthorized => Unauthorized(SessionExpiredResponse.CreateDefault()),
            RefreshAttemptStatus.UnknownRole => StatusCode(StatusCodes.Status403Forbidden, new
            {
                error = result.ErrorMessage,
                code = result.ErrorCode,
            }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "An unexpected error occurred during session keep-alive.",
                code = "KEEPALIVE_ERROR",
            }),
        };
    }

    /// <summary>
    /// POST /api/v1/auth/session/sign-out
    /// Invalidates current access token and linked refresh token family for deterministic session teardown (AC-3).
    /// </summary>
    [Authorize]
    [HttpPost("session/sign-out")]
    public async Task<IActionResult> SignOut([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        var response = await _loginSessionService.SignOutAsync(
            request.RefreshToken,
            CurrentTokenJti,
            CurrentTokenExpiryUtc,
            ClientIp,
            cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// POST /api/v1/auth/register
    /// Provisions a new inactive patient account and dispatches the email verification link (AC-1).
    /// Idempotent for pending (unverified) accounts — returns the same verification-pending
    /// contract without creating a duplicate user (edge case).
    /// Returns an inline-safe duplicate-email response with a password-reset handoff for
    /// already-active accounts (AC-3).
    /// Returns 422 with field-level errors for invalid payloads or weak passwords (AC-5).
    /// </summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterPatientRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return UnprocessableEntity(ModelState);

        var result = await _registrationService.RegisterAsync(request, cancellationToken);

        return result.Outcome switch
        {
            RegistrationOutcome.Created =>
                StatusCode(StatusCodes.Status201Created, result.Pending),

            RegistrationOutcome.PendingExists =>
                Ok(result.Pending),

            RegistrationOutcome.ActiveDuplicate =>
                Conflict(result.Duplicate),

            RegistrationOutcome.PasswordValidationFailed =>
                UnprocessableEntity(new { errors = new { Password = result.Errors } }),

            RegistrationOutcome.IdentityError =>
                UnprocessableEntity(new { errors = new { General = result.Errors } }),

            _ => StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "An unexpected error occurred during registration." })
        };
    }

    /// <summary>
    /// GET /api/v1/auth/verify-email
    /// Activates a pending account when a valid confirmation token is provided.
    /// Returns deterministic states for activated, already-verified, and expired/invalid links.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("verify-email")]
    public async Task<IActionResult> VerifyEmail(
        [FromQuery] string userId,
        [FromQuery] string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        {
            return Ok(new VerifyEmailResponse(
                Status: VerifyEmailStatuses.LinkExpired,
                Code: "INVALID_REQUEST",
                Message: "Verification link is invalid.",
                RedirectUrl: null,
                CanResendVerification: true));
        }

        var response = await _emailVerificationService.VerifyEmailAsync(
            userId,
            token,
            ClientIp,
            cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// POST /api/v1/auth/resend-verification
    /// Re-dispatches a verification email only for pending inactive accounts.
    /// The response is generic to avoid account enumeration.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(ModelState);
        }

        var response = await _emailVerificationService.ResendVerificationAsync(
            request,
            ClientIp,
            cancellationToken);

        return Ok(response);
    }
}
