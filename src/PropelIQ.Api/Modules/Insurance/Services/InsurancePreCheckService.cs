using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Insurance.Models;

namespace PropelIQ.Api.Modules.Insurance.Services;

public sealed class InsurancePreCheckOptions
{
    public int LookupTimeoutSeconds { get; set; } = 2;
}

public interface IInsurancePreCheckService
{
    Task<InsurancePreCheckResult> RunSoftPreCheckAsync(
        InsurancePreCheckRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class InsurancePreCheckService : IInsurancePreCheckService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly InsurancePreCheckOptions _options;
    private readonly ILogger<InsurancePreCheckService> _logger;

    public InsurancePreCheckService(
        PropelIQDbContext dbContext,
        IOptions<InsurancePreCheckOptions> options,
        ILogger<InsurancePreCheckService> logger)
    {
        _dbContext = dbContext;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<InsurancePreCheckResult> RunSoftPreCheckAsync(
        InsurancePreCheckRequest request,
        CancellationToken cancellationToken = default)
    {
        var providerName = Normalize(request.ProviderName);
        var memberId = Normalize(request.MemberId);

        if (string.IsNullOrWhiteSpace(providerName) || string.IsNullOrWhiteSpace(memberId))
        {
            return CreateResult(InsurancePreCheckStatus.NotProvided, lookupTimedOut: false);
        }

        var timeoutSeconds = Math.Clamp(_options.LookupTimeoutSeconds, 1, 10);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            var activeRecords = _dbContext.InsuranceRecords
                .AsNoTracking()
                .Where(x => x.IsActive);

            var exactMatch = await activeRecords
                .Where(x => EF.Functions.ILike(x.ProviderName, providerName))
                .Where(x => EF.Functions.ILike(x.MemberId, memberId))
                .OrderBy(x => x.ProviderName)
                .ThenBy(x => x.MemberId)
                .Select(x => x.InsuranceRecordId)
                .FirstOrDefaultAsync(timeoutCts.Token);

            if (exactMatch != Guid.Empty)
            {
                return CreateResult(InsurancePreCheckStatus.Verified, lookupTimedOut: false);
            }

            var exactProviderRecordExists = await activeRecords
                .Where(x => EF.Functions.ILike(x.ProviderName, providerName))
                .OrderBy(x => x.ProviderName)
                .ThenBy(x => x.MemberId)
                .Select(x => x.InsuranceRecordId)
                .AnyAsync(timeoutCts.Token);

            if (exactProviderRecordExists)
            {
                return CreateResult(InsurancePreCheckStatus.Unverified, lookupTimedOut: false);
            }

            var prefixPattern = EscapeLikePattern(providerName) + "%";

            var prefixFallbackCandidate = await activeRecords
                .Where(x => EF.Functions.ILike(x.ProviderName, prefixPattern))
                .OrderBy(x => x.ProviderName)
                .ThenBy(x => x.MemberId)
                .Select(x => new { x.ProviderName, x.MemberId })
                .FirstOrDefaultAsync(timeoutCts.Token);

            if (prefixFallbackCandidate is null)
            {
                return CreateResult(InsurancePreCheckStatus.NotFound, lookupTimedOut: false);
            }

            _logger.LogInformation(
                "Insurance pre-check used prefix fallback for provider input {ProviderName}.",
                providerName);

            var status = string.Equals(prefixFallbackCandidate.MemberId, memberId, StringComparison.OrdinalIgnoreCase)
                ? InsurancePreCheckStatus.Verified
                : InsurancePreCheckStatus.Unverified;

            return CreateResult(status, lookupTimedOut: false);
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Insurance pre-check timed out after {TimeoutSeconds}s for provider input {ProviderName}.",
                timeoutSeconds,
                providerName);

            return CreateResult(InsurancePreCheckStatus.CheckUnavailable, lookupTimedOut: true);
        }
    }

    private static InsurancePreCheckResult CreateResult(InsurancePreCheckStatus status, bool lookupTimedOut)
    {
        return new InsurancePreCheckResult(
            Status: status,
            StatusLabel: status.ToStatusLabel(),
            Disclaimer: InsurancePreCheckDisclaimers.SoftCheckOnly,
            IsSoftCheckOnly: true,
            LookupTimedOut: lookupTimedOut);
    }

    private static string Normalize(string? value)
    {
        return (value ?? string.Empty).Trim();
    }

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }
}