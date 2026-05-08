using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public enum LoginAttemptStatus
{
    Success,
    InvalidCredentials,
    AccountLocked,
    UnknownRole,
}

public enum RefreshAttemptStatus
{
    Success,
    Unauthorized,
    UnknownRole,
}

public sealed record LoginAttemptResult(
    LoginAttemptStatus Status,
    LoginResponse? Response = null,
    string? ErrorCode = null,
    string? ErrorMessage = null);

public sealed record RefreshAttemptResult(
    RefreshAttemptStatus Status,
    LoginResponse? Response = null,
    string? ErrorCode = null,
    string? ErrorMessage = null);

public sealed class LoginSessionService
{
    private static readonly TimeSpan RefreshTokenExpiry = TimeSpan.FromDays(7);
    private static readonly HashSet<string> KnownRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Patient",
        "Staff",
        "Admin",
    };

    private readonly UserManager<AppUser> _userManager;
    private readonly JwtService _jwtService;
    private readonly PropelIQDbContext _db;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly TimeSpan _lockoutWindow;
    private readonly ILogger<LoginSessionService> _logger;

    public LoginSessionService(
        UserManager<AppUser> userManager,
        JwtService jwtService,
        PropelIQDbContext db,
        ITokenRevocationService tokenRevocationService,
        IOptions<IdentityOptions> identityOptions,
        ILogger<LoginSessionService> logger)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _db = db;
        _tokenRevocationService = tokenRevocationService;
        _lockoutWindow = identityOptions.Value.Lockout.DefaultLockoutTimeSpan;
        _logger = logger;
    }

    public async Task<LoginAttemptResult> LoginAsync(
        LoginRequest request,
        string? sourceIp,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            return InvalidCredentialsResult();
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            await WriteSecurityAuditAsync("ACCOUNT_LOCKED_ATTEMPT", user.Id, sourceIp, null, cancellationToken);
            return LockedResult();
        }

        // Keep response generic for inactive/unverified accounts to avoid account-state disclosure.
        if (!user.IsActive || !user.EmailConfirmed)
        {
            await WriteSecurityAuditAsync("LOGIN_FAILED", user.Id, sourceIp, "STATE_INVALID", cancellationToken);
            return InvalidCredentialsResult();
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            var failedAttempts = await _userManager.GetAccessFailedCountAsync(user);

            await WriteSecurityAuditAsync(
                "LOGIN_FAILED",
                user.Id,
                sourceIp,
                $"FAILED_ATTEMPTS={failedAttempts}",
                cancellationToken);

            // Lock after five failures; the lock is enforced from the next attempt (6th).
            if (failedAttempts >= 5)
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.Add(_lockoutWindow));
                await WriteSecurityAuditAsync("ACCOUNT_LOCKED", user.Id, sourceIp, null, cancellationToken);
            }

            return InvalidCredentialsResult();
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = ResolveKnownRole(roles);

        if (primaryRole is null)
        {
            await WriteSecurityAuditAsync("UNKNOWN_ROLE_CLAIM", user.Id, sourceIp, null, cancellationToken);
            _logger.LogWarning("Unknown role assignment detected during login for user {UserId}.", user.Id);

            return new LoginAttemptResult(
                Status: LoginAttemptStatus.UnknownRole,
                ErrorCode: "UNKNOWN_ROLE",
                ErrorMessage: "Access denied.");
        }

        var accessToken = _jwtService.GenerateAccessToken(user, roles);
        var expiresAt = DateTime.UtcNow.AddMinutes(15);
        var (rawRefreshToken, tokenHash) = _jwtService.GenerateRefreshToken();
        var familyId = Guid.NewGuid().ToString("N");

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            FamilyId = familyId,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenExpiry),
        });

        await _db.SaveChangesAsync(cancellationToken);
        await WriteSecurityAuditAsync("LOGIN_SUCCESS", user.Id, sourceIp, $"ROLE={primaryRole}", cancellationToken);

        return new LoginAttemptResult(
            Status: LoginAttemptStatus.Success,
            Response: new LoginResponse(
                AccessToken: accessToken,
                RefreshToken: rawRefreshToken,
                ExpiresIn: 900,
                AccessTokenExpiresAtUtc: expiresAt,
                Role: primaryRole));
    }

    public async Task<RefreshAttemptResult> RefreshAsync(
        string refreshToken,
        string? sourceIp,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return UnauthorizedResult();
        }

        var tokenHash = _jwtService.HashToken(refreshToken);

        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (stored is null || stored.ExpiresAt <= DateTime.UtcNow)
        {
            await WriteSecurityAuditAsync("REFRESH_FAILED", null, sourceIp, "INVALID_OR_EXPIRED", cancellationToken);
            return UnauthorizedResult();
        }

        if (!stored.User.IsActive)
        {
            var familyTokens = await _db.RefreshTokens
                .Where(t => t.FamilyId == stored.FamilyId)
                .ToListAsync(cancellationToken);

            foreach (var familyToken in familyTokens)
            {
                familyToken.IsRevoked = true;
            }

            await _db.SaveChangesAsync(cancellationToken);
            await WriteSecurityAuditAsync("REFRESH_FAILED", stored.UserId, sourceIp, "ACCOUNT_INACTIVE", cancellationToken);
            return UnauthorizedResult();
        }

        if (stored.IsRevoked)
        {
            var familyTokens = await _db.RefreshTokens
                .Where(t => t.FamilyId == stored.FamilyId)
                .ToListAsync(cancellationToken);

            foreach (var familyToken in familyTokens)
            {
                familyToken.IsRevoked = true;
            }

            await _db.SaveChangesAsync(cancellationToken);
            await WriteSecurityAuditAsync("TOKEN_REPLAY", stored.UserId, sourceIp, $"FAMILY={stored.FamilyId}", cancellationToken);

            return UnauthorizedResult();
        }

        stored.IsRevoked = true;

        var roles = await _userManager.GetRolesAsync(stored.User);
        var primaryRole = ResolveKnownRole(roles);

        if (primaryRole is null)
        {
            await _db.SaveChangesAsync(cancellationToken);
            await WriteSecurityAuditAsync("UNKNOWN_ROLE_CLAIM", stored.UserId, sourceIp, null, cancellationToken);

            return new RefreshAttemptResult(
                Status: RefreshAttemptStatus.UnknownRole,
                ErrorCode: "UNKNOWN_ROLE",
                ErrorMessage: "Access denied.");
        }

        var accessToken = _jwtService.GenerateAccessToken(stored.User, roles);
        var expiresAt = DateTime.UtcNow.AddMinutes(15);
        var (newRawRefreshToken, newTokenHash) = _jwtService.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = stored.UserId,
            TokenHash = newTokenHash,
            FamilyId = stored.FamilyId,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenExpiry),
        });

        await _db.SaveChangesAsync(cancellationToken);
        await WriteSecurityAuditAsync("REFRESH_SUCCESS", stored.UserId, sourceIp, null, cancellationToken);

        return new RefreshAttemptResult(
            Status: RefreshAttemptStatus.Success,
            Response: new LoginResponse(
                AccessToken: accessToken,
                RefreshToken: newRawRefreshToken,
                ExpiresIn: 900,
                AccessTokenExpiresAtUtc: expiresAt,
                Role: primaryRole));
    }

    public async Task<RefreshAttemptResult> KeepAliveAsync(
        string refreshToken,
        string? currentAccessTokenJti,
        DateTimeOffset? currentAccessTokenExpiryUtc,
        string? sourceIp,
        CancellationToken cancellationToken)
    {
        var refreshResult = await RefreshAsync(refreshToken, sourceIp, cancellationToken);
        if (refreshResult.Status != RefreshAttemptStatus.Success)
        {
            await WriteSecurityAuditAsync("KEEPALIVE_FAILED", null, sourceIp, refreshResult.ErrorCode, cancellationToken);
            return refreshResult;
        }

        if (!string.IsNullOrWhiteSpace(currentAccessTokenJti) && currentAccessTokenExpiryUtc.HasValue)
        {
            await _tokenRevocationService.RevokeTokenAsync(
                currentAccessTokenJti,
                currentAccessTokenExpiryUtc.Value,
                "KEEPALIVE_ROTATED",
                cancellationToken);
        }

        await WriteSecurityAuditAsync("KEEPALIVE_SUCCESS", null, sourceIp, null, cancellationToken);
        return refreshResult;
    }

    public async Task<SessionStateResponse> SignOutAsync(
        string? refreshToken,
        string? currentAccessTokenJti,
        DateTimeOffset? currentAccessTokenExpiryUtc,
        string? sourceIp,
        CancellationToken cancellationToken)
    {
        string? userId = null;
        var details = "ACCESS_REVOKED";

        if (!string.IsNullOrWhiteSpace(currentAccessTokenJti) && currentAccessTokenExpiryUtc.HasValue)
        {
            await _tokenRevocationService.RevokeTokenAsync(
                currentAccessTokenJti,
                currentAccessTokenExpiryUtc.Value,
                "USER_SIGN_OUT",
                cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var tokenHash = _jwtService.HashToken(refreshToken);
            var stored = await _db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

            if (stored is not null)
            {
                userId = stored.UserId;
                details = $"FAMILY={stored.FamilyId}";

                var familyTokens = await _db.RefreshTokens
                    .Where(t => t.FamilyId == stored.FamilyId)
                    .ToListAsync(cancellationToken);

                foreach (var familyToken in familyTokens)
                {
                    familyToken.IsRevoked = true;
                }

                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        await WriteSecurityAuditAsync("SIGNOUT_SUCCESS", userId, sourceIp, details, cancellationToken);
        return SessionStateResponse.SignedOut();
    }

    private async Task WriteSecurityAuditAsync(
        string action,
        string? actorUserId,
        string? sourceIp,
        string? details,
        CancellationToken cancellationToken)
    {
        _db.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            Action = action,
            ActorUserId = actorUserId,
            IpAddress = sourceIp,
            Details = details,
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string? ResolveKnownRole(IEnumerable<string> roles)
    {
        foreach (var role in roles)
        {
            if (KnownRoles.Contains(role))
            {
                return role;
            }
        }

        return null;
    }

    private static LoginAttemptResult InvalidCredentialsResult() =>
        new(
            Status: LoginAttemptStatus.InvalidCredentials,
            ErrorCode: "INVALID_CREDENTIALS",
            ErrorMessage: "Invalid email or password.");

    private static LoginAttemptResult LockedResult() =>
        new(
            Status: LoginAttemptStatus.AccountLocked,
            ErrorCode: "ACCOUNT_LOCKED",
            ErrorMessage: "Account locked. Contact support to unlock.");

    private static RefreshAttemptResult UnauthorizedResult() =>
        new(
            Status: RefreshAttemptStatus.Unauthorized,
            ErrorCode: "INVALID_REFRESH_TOKEN",
            ErrorMessage: "Invalid or expired refresh token.");
}
