using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.UserManagement.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private static readonly TimeSpan RefreshTokenExpiry = TimeSpan.FromDays(7);

    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly JwtService _jwtService;
    private readonly PropelIQDbContext _db;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        JwtService jwtService,
        PropelIQDbContext db,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtService = jwtService;
        _db = db;
        _logger = logger;
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private async Task WriteAuditAsync(string action, string? actorUserId, string? details = null)
    {
        _db.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            Action = action,
            ActorUserId = actorUserId,
            IpAddress = ClientIp,
            Details = details
        });
        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// POST /api/v1/auth/login
    /// Validates credentials and issues a JWT access token + refresh token (AC-1).
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Unauthorized(new { error = "Invalid credentials." });

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Account locked for user {UserId}. IP: {IP}", user.Id, ClientIp);
            await WriteAuditAsync("ACCOUNT_LOCKED", user.Id);
            return Unauthorized(new { error = "Account locked." }); // AC-5
        }

        if (!result.Succeeded)
        {
            _logger.LogWarning("Failed login attempt for email: {Email}. IP: {IP}", request.Email, ClientIp);
            await WriteAuditAsync("LOGIN_FAILED", user.Id);
            return Unauthorized(new { error = "Invalid credentials." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _jwtService.GenerateAccessToken(user, roles);
        var (rawRefreshToken, tokenHash) = _jwtService.GenerateRefreshToken();
        var familyId = Guid.NewGuid().ToString();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            FamilyId = familyId,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenExpiry)
        });
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} logged in successfully.", user.Id);
        return Ok(new TokenResponse(accessToken, rawRefreshToken, 900)); // 900 = 15 min in seconds
    }

    /// <summary>
    /// POST /api/v1/auth/refresh
    /// Validates refresh token, rotates the pair, and invalidates the old token (AC-4).
    /// Detects replay attacks by revoking the entire family on reuse.
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        var hash = _jwtService.HashToken(request.RefreshToken);

        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (stored is null || stored.ExpiresAt < DateTime.UtcNow)
            return Unauthorized(new { error = "Invalid or expired refresh token." });

        // Replay detection: token already revoked → entire family is compromised
        if (stored.IsRevoked)
        {
            _logger.LogWarning(
                "Refresh token replay detected. FamilyId: {FamilyId}, UserId: {UserId}. IP: {IP}",
                stored.FamilyId, stored.UserId, ClientIp);

            var familyTokens = await _db.RefreshTokens
                .Where(t => t.FamilyId == stored.FamilyId)
                .ToListAsync();

            foreach (var token in familyTokens)
                token.IsRevoked = true;

            await WriteAuditAsync(
                "TOKEN_REPLAY",
                stored.UserId,
                $"{{\"familyId\":\"{stored.FamilyId}\"}}");

            await _db.SaveChangesAsync();
            return Unauthorized(new { error = "Token reuse detected. Please log in again." });
        }

        // Revoke the used token
        stored.IsRevoked = true;

        // Issue new token pair — same FamilyId preserves the lineage
        var user = stored.User;
        var roles = await _userManager.GetRolesAsync(user);
        var newAccessToken = _jwtService.GenerateAccessToken(user, roles);
        var (newRawRefresh, newHash) = _jwtService.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            FamilyId = stored.FamilyId,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenExpiry)
        });

        await _db.SaveChangesAsync();

        _logger.LogInformation("Refresh token rotated for user {UserId}.", user.Id);
        return Ok(new TokenResponse(newAccessToken, newRawRefresh, 900));
    }
}
