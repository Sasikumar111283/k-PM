using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ClinIQ.Server.Configuration;
using ClinIQ.Server.Data;
using ClinIQ.Server.Data.Entities;
using ClinIQ.Server.Models.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClinIQ.Server.Services;

/// <summary>
/// Implements credential validation, JWT issuance, and rotating refresh token logic.
/// Security invariants:
///   - Generic "Invalid email or password" message on any credential failure (AC-2, OWASP A07).
///   - Refresh tokens stored as SHA-256 hash only — raw value travels only in the HttpOnly cookie.
///   - JWT Secret sourced exclusively from JwtOptions.Secret (injected from env var JWT_SECRET).
///   - All security events appended to AuditLog (DR-004).
/// </summary>
public sealed class AuthService : IAuthService
{
    private const string RefreshTokenCookieName = "X-Refresh-Token";
    private const string GenericCredentialError = "Invalid email or password.";
    private const string DeactivatedAccountError = "Your account has been deactivated. Contact your administrator.";
    private const int RefreshTokenByteLength = 64;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly JwtOptions _jwtOptions;
    private readonly IAuditLogService _auditLog;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        IOptions<JwtOptions> jwtOptions,
        IAuditLogService auditLog,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _db = db;
        _jwtOptions = jwtOptions.Value;
        _auditLog = auditLog;
        _logger = logger;
    }

    // -------------------------------------------------------------------------
    // Login
    // -------------------------------------------------------------------------

    public async Task<AuthResult> LoginAsync(LoginRequest request, HttpContext httpContext)
    {
        var (ip, ua) = GetClientInfo(httpContext);

        // Lookup by normalised email — do not disclose whether email exists (AC-2).
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            await _auditLog.LogAsync(AuditLogService.LoginFailure, "Auth", null, ip, ua);
            return AuthResult.Failure(GenericCredentialError);
        }

        // Deactivated account check — descriptive message permitted per spec edge case.
        if (!user.IsActive)
        {
            await _auditLog.LogAsync(AuditLogService.LoginFailure, "Auth", user.Id, ip, ua,
                "{\"reason\":\"AccountDeactivated\"}");
            return AuthResult.Failure(DeactivatedAccountError);
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _auditLog.LogAsync(AuditLogService.LoginFailure, "Auth", user.Id, ip, ua);
            return AuthResult.Failure(GenericCredentialError);
        }

        var response = await IssueTokensAsync(user, httpContext);

        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        await _auditLog.LogAsync(AuditLogService.LoginSuccess, "Auth", user.Id, ip, ua);

        return AuthResult.Success(response);
    }

    // -------------------------------------------------------------------------
    // Refresh
    // -------------------------------------------------------------------------

    public async Task<AuthResult> RefreshAsync(HttpContext httpContext)
    {
        var (ip, ua) = GetClientInfo(httpContext);

        if (!httpContext.Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawToken)
            || string.IsNullOrWhiteSpace(rawToken))
        {
            return AuthResult.Failure("No refresh token provided.");
        }

        var tokenHash = ComputeSha256Hash(rawToken);

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.RefreshTokenHash == tokenHash);

        if (user is null || user.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            // Expired or invalid — clear cookie defensively.
            ClearRefreshCookie(httpContext);
            return AuthResult.Failure("Refresh token is invalid or expired.");
        }

        var response = await IssueTokensAsync(user, httpContext);

        await _auditLog.LogAsync(AuditLogService.TokenRefresh, "Auth", user.Id, ip, ua);

        return AuthResult.Success(response);
    }

    // -------------------------------------------------------------------------
    // Logout
    // -------------------------------------------------------------------------

    public async Task LogoutAsync(HttpContext httpContext)
    {
        var (ip, ua) = GetClientInfo(httpContext);
        string? userId = null;

        if (httpContext.Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawToken)
            && !string.IsNullOrWhiteSpace(rawToken))
        {
            var tokenHash = ComputeSha256Hash(rawToken);
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.RefreshTokenHash == tokenHash);

            if (user is not null)
            {
                userId = user.Id;
                user.RefreshTokenHash = null;
                user.RefreshTokenExpiresAt = null;
                await _userManager.UpdateAsync(user);
            }
        }

        ClearRefreshCookie(httpContext);
        await _auditLog.LogAsync(AuditLogService.Logout, "Auth", userId, ip, ua);
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Generates a new JWT + refresh token pair, persists the token hash,
    /// and sets the HttpOnly cookie.
    /// </summary>
    private async Task<LoginResponse> IssueTokensAsync(
        ApplicationUser user, HttpContext httpContext)
    {
        var accessToken = GenerateJwt(user);
        var (rawRefresh, refreshHash) = GenerateRefreshToken();

        user.RefreshTokenHash = refreshHash;
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenExpiryDays);
        await _userManager.UpdateAsync(user);

        SetRefreshCookie(httpContext, rawRefresh);

        return new LoginResponse
        {
            AccessToken = accessToken,
            Role = user.Role,
            ExpiresIn = _jwtOptions.AccessTokenExpiryMinutes * 60
        };
    }

    /// <summary>Builds a signed HS256 JWT with role and sub claims.</summary>
    private string GenerateJwt(ApplicationUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenExpiryMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>
    /// Generates a cryptographically secure refresh token.
    /// Returns the raw Base64URL value (for the cookie) and its SHA-256 hash (for storage).
    /// </summary>
    private static (string Raw, string Hash) GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(RefreshTokenByteLength);
        var raw = Convert.ToBase64String(bytes);
        var hash = ComputeSha256Hash(raw);
        return (raw, hash);
    }

    /// <summary>Computes a hex-encoded SHA-256 hash. Used for refresh token storage.</summary>
    private static string ComputeSha256Hash(string input)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hashBytes);
    }

    /// <summary>
    /// Sets the HttpOnly, Secure, SameSite=Strict refresh token cookie.
    /// Path is scoped to /api/v1/auth/refresh so the cookie is not sent
    /// to any other endpoint (TR-006, OWASP Session Management).
    /// </summary>
    private void SetRefreshCookie(HttpContext httpContext, string rawToken)
    {
        httpContext.Response.Cookies.Append(RefreshTokenCookieName, rawToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth/refresh",
            Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenExpiryDays),
            IsEssential = true
        });
    }

    /// <summary>Expires the refresh cookie by sending an empty value with an expiry in the past.</summary>
    private static void ClearRefreshCookie(HttpContext httpContext)
    {
        httpContext.Response.Cookies.Append(RefreshTokenCookieName, string.Empty, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth/refresh",
            Expires = DateTimeOffset.UnixEpoch
        });
    }

    private static (string Ip, string UserAgent) GetClientInfo(HttpContext httpContext)
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var ua = httpContext.Request.Headers.UserAgent.ToString();
        return (ip, ua);
    }
}
