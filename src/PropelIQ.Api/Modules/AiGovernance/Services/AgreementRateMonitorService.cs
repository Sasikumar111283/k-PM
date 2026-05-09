using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using PropelIQ.Api.Modules.AiGovernance.Models;

namespace PropelIQ.Api.Modules.AiGovernance.Services;

public sealed class AgreementRateMonitorOptions
{
    public decimal MinimumAgreementRate { get; set; } = 0.95m;
    public int PostDeployWatchWindowHours { get; set; } = 24;
    public int MinimumSampleSize { get; set; } = 20;
    public int PollIntervalSeconds { get; set; } = 60;
}

public interface IAgreementRateSnapshotStore
{
    Task SaveLatestAsync(AgreementRateSnapshotDto snapshot, CancellationToken cancellationToken = default);
    Task<AgreementRateSnapshotDto?> GetLatestAsync(CancellationToken cancellationToken = default);
}

public sealed class DistributedAgreementRateSnapshotStore : IAgreementRateSnapshotStore
{
    private const string SnapshotCacheKey = "ai:governance:agreement-rate:latest";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDistributedCache _cache;

    public DistributedAgreementRateSnapshotStore(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task SaveLatestAsync(AgreementRateSnapshotDto snapshot, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(snapshot, JsonOptions);
        await _cache.SetStringAsync(
            SnapshotCacheKey,
            payload,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(2),
            },
            cancellationToken);
    }

    public async Task<AgreementRateSnapshotDto?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        var payload = await _cache.GetStringAsync(SnapshotCacheKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        return JsonSerializer.Deserialize<AgreementRateSnapshotDto>(payload, JsonOptions);
    }
}

public interface IAgreementRateMonitorService
{
    Task PushSnapshotAsync(AgreementRateSnapshotDto snapshot, CancellationToken cancellationToken = default);
    Task<AgreementRateAlertStateDto> EvaluateLatestAsync(CancellationToken cancellationToken = default);
    Task<AgreementRateAlertStateDto> GetCurrentStateAsync(CancellationToken cancellationToken = default);
}

public sealed class AgreementRateMonitorService : IAgreementRateMonitorService
{
    private readonly IAgreementRateSnapshotStore _snapshotStore;
    private readonly IModelVersionPinningService _modelVersionPinningService;
    private readonly IOptionsMonitor<AgreementRateMonitorOptions> _options;
    private readonly ILogger<AgreementRateMonitorService> _logger;

    private AgreementRateAlertStateDto _state = new(
        AlertActive: false,
        LatestAgreementRate: null,
        LatestSampleSize: 0,
        LatestEvaluatedAtUtc: null,
        WatchWindowEndsAtUtc: null,
        RollbackReady: false,
        ActiveModelVersion: "unknown",
        PreviousModelVersion: null,
        AlertReason: null);

    public AgreementRateMonitorService(
        IAgreementRateSnapshotStore snapshotStore,
        IModelVersionPinningService modelVersionPinningService,
        IOptionsMonitor<AgreementRateMonitorOptions> options,
        ILogger<AgreementRateMonitorService> logger)
    {
        _snapshotStore = snapshotStore;
        _modelVersionPinningService = modelVersionPinningService;
        _options = options;
        _logger = logger;
    }

    public Task PushSnapshotAsync(AgreementRateSnapshotDto snapshot, CancellationToken cancellationToken = default)
    {
        if (snapshot.AgreementRate < 0m || snapshot.AgreementRate > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(snapshot.AgreementRate), "AgreementRate must be between 0 and 1.");
        }

        if (snapshot.SampleSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(snapshot.SampleSize), "SampleSize must be zero or greater.");
        }

        var normalized = snapshot with
        {
            CapturedAtUtc = snapshot.CapturedAtUtc == default ? DateTime.UtcNow : snapshot.CapturedAtUtc,
            Source = string.IsNullOrWhiteSpace(snapshot.Source) ? "unknown" : snapshot.Source,
        };

        return _snapshotStore.SaveLatestAsync(normalized, cancellationToken);
    }

    public async Task<AgreementRateAlertStateDto> EvaluateLatestAsync(CancellationToken cancellationToken = default)
    {
        var options = _options.CurrentValue;
        var snapshot = await _snapshotStore.GetLatestAsync(cancellationToken);
        var manifest = await _modelVersionPinningService.GetCurrentManifestAsync(cancellationToken);
        var rollbackReadiness = await _modelVersionPinningService.GetRollbackReadinessAsync(cancellationToken);

        var watchWindowHours = Math.Clamp(options.PostDeployWatchWindowHours, 1, 168);
        var watchWindowEnds = manifest.DeployedAtUtc.AddHours(watchWindowHours);
        var now = DateTime.UtcNow;

        if (snapshot is null)
        {
            _state = _state with
            {
                ActiveModelVersion = manifest.ActiveModelVersion,
                PreviousModelVersion = manifest.PreviousModelVersion,
                WatchWindowEndsAtUtc = watchWindowEnds,
                RollbackReady = rollbackReadiness.RollbackReady,
                AlertActive = false,
                AlertReason = "No agreement snapshot available yet.",
            };

            return _state;
        }

        var activeWatchWindow = now <= watchWindowEnds;
        var enoughSamples = snapshot.SampleSize >= Math.Max(1, options.MinimumSampleSize);
        var thresholdBreached = snapshot.AgreementRate < options.MinimumAgreementRate;
        var alertActive = activeWatchWindow && enoughSamples && thresholdBreached;

        string? reason = null;
        if (!activeWatchWindow)
        {
            reason = "Agreement watch window expired.";
        }
        else if (!enoughSamples)
        {
            reason = "Agreement sample size is below minimum threshold.";
        }
        else if (thresholdBreached)
        {
            reason = $"Agreement rate dropped below threshold ({snapshot.AgreementRate:P2} < {options.MinimumAgreementRate:P2}).";
            _logger.LogError(
                "AI-Human agreement rate threshold breach detected. AgreementRate={AgreementRate}, Threshold={Threshold}, ActiveModel={ActiveModel}, PreviousModel={PreviousModel}",
                snapshot.AgreementRate,
                options.MinimumAgreementRate,
                manifest.ActiveModelVersion,
                manifest.PreviousModelVersion ?? "none");
        }

        _state = new AgreementRateAlertStateDto(
            AlertActive: alertActive,
            LatestAgreementRate: snapshot.AgreementRate,
            LatestSampleSize: snapshot.SampleSize,
            LatestEvaluatedAtUtc: now,
            WatchWindowEndsAtUtc: watchWindowEnds,
            RollbackReady: rollbackReadiness.RollbackReady,
            ActiveModelVersion: manifest.ActiveModelVersion,
            PreviousModelVersion: manifest.PreviousModelVersion,
            AlertReason: reason);

        return _state;
    }

    public async Task<AgreementRateAlertStateDto> GetCurrentStateAsync(CancellationToken cancellationToken = default)
    {
        if (_state.LatestEvaluatedAtUtc is null)
        {
            return await EvaluateLatestAsync(cancellationToken);
        }

        return _state;
    }
}

public sealed class AgreementRateMonitorHostedService : BackgroundService
{
    private readonly IAgreementRateMonitorService _monitorService;
    private readonly IOptionsMonitor<AgreementRateMonitorOptions> _options;
    private readonly ILogger<AgreementRateMonitorHostedService> _logger;

    public AgreementRateMonitorHostedService(
        IAgreementRateMonitorService monitorService,
        IOptionsMonitor<AgreementRateMonitorOptions> options,
        ILogger<AgreementRateMonitorHostedService> logger)
    {
        _monitorService = monitorService;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _monitorService.EvaluateLatestAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Agreement rate monitor iteration failed.");
            }

            var pollSeconds = Math.Clamp(_options.CurrentValue.PollIntervalSeconds, 10, 3600);
            await Task.Delay(TimeSpan.FromSeconds(pollSeconds), stoppingToken);
        }
    }
}
