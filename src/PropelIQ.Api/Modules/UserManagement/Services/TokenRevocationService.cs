using Microsoft.Extensions.Caching.Distributed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Entities;
using StackExchange.Redis;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public interface ITokenRevocationService
{
    Task RevokeTokenAsync(string jti, DateTimeOffset expiresAtUtc, string reason, CancellationToken cancellationToken = default);
    Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken = default);
    Task<int> RevokeRefreshTokensByUserIdAsync(string userId, string reason, CancellationToken cancellationToken = default);
    Task<bool> RevokeUserSessionsAsync(string userId, string reason, CancellationToken cancellationToken = default);
}

public sealed class TokenRevocationService : ITokenRevocationService
{
    private readonly IDistributedCache _cache;
    private readonly PropelIQDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<TokenRevocationService> _logger;
    private readonly string _keyPrefix;

    public TokenRevocationService(
        IDistributedCache cache,
        PropelIQDbContext db,
        UserManager<AppUser> userManager,
        IConfiguration configuration,
        ILogger<TokenRevocationService> logger)
    {
        _cache = cache;
        _db = db;
        _userManager = userManager;
        _logger = logger;
        _keyPrefix = configuration["Session:RevocationKeyPrefix"] ?? "auth:revoked:jti:";
    }

    public async Task RevokeTokenAsync(
        string jti,
        DateTimeOffset expiresAtUtc,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return;
        }

        var ttl = expiresAtUtc - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero)
        {
            return;
        }

        try
        {
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl,
            };

            await _cache.SetStringAsync(BuildKey(jti), reason, options, cancellationToken);
        }
        catch (Exception ex) when (ex is RedisException or RedisConnectionException or OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to revoke token JTI={Jti}.", jti);
            throw;
        }
    }

    public async Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return false;
        }

        try
        {
            var value = await _cache.GetStringAsync(BuildKey(jti), cancellationToken);
            return !string.IsNullOrWhiteSpace(value);
        }
        catch (Exception ex) when (ex is RedisException or RedisConnectionException or OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to validate revoked token JTI={Jti}.", jti);
            throw;
        }
    }

    public async Task<int> RevokeRefreshTokensByUserIdAsync(string userId, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        var activeTokens = await _db.RefreshTokens
            .Where(token => token.UserId == userId && !token.IsRevoked && token.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        if (activeTokens.Count == 0)
        {
            return 0;
        }

        foreach (var token in activeTokens)
        {
            token.IsRevoked = true;
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Refresh tokens revoked for user {UserId}. Count={Count}; Reason={Reason}",
            userId,
            activeTokens.Count,
            reason);

        return activeTokens.Count;
    }

    public async Task<bool> RevokeUserSessionsAsync(string userId, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        await RevokeRefreshTokensByUserIdAsync(userId, reason, cancellationToken);

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return false;
        }

        var stampResult = await _userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            _logger.LogWarning(
                "Security stamp rotation failed for user {UserId}. Reason={Reason}; Errors={Errors}",
                userId,
                reason,
                string.Join("; ", stampResult.Errors.Select(error => error.Description)));
            return false;
        }

        _logger.LogInformation("User sessions invalidated for user {UserId}. Reason={Reason}", userId, reason);
        return true;
    }

    private string BuildKey(string jti) => $"{_keyPrefix}{jti}";
}
