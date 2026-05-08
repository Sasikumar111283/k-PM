using Hangfire;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Cache;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Swap.Jobs;
using PropelIQ.Api.Modules.Waitlist.Jobs;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface ISlotLifecycleService
{
    Task<string> ScheduleReservedReleaseAsync(
        Guid slotId,
        TimeSpan holdWindow,
        CancellationToken cancellationToken = default);

    Task CancelReservedReleaseAsync(Guid slotId, CancellationToken cancellationToken = default);

    Task ReleaseReservedSlotAsync(Guid slotId, CancellationToken cancellationToken = default);

    Task TriggerSlotAvailableAutomationAsync(Guid slotId, CancellationToken cancellationToken = default);
}

public sealed class SlotLifecycleService : ISlotLifecycleService
{
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ISlotCacheService _slotCacheService;
    private readonly ISlotAvailabilityCacheService _slotAvailabilityCacheService;
    private readonly ILogger<SlotLifecycleService> _logger;

    public SlotLifecycleService(
        IBackgroundJobClient backgroundJobClient,
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ISlotCacheService slotCacheService,
        ISlotAvailabilityCacheService slotAvailabilityCacheService,
        ILogger<SlotLifecycleService> logger)
    {
        _backgroundJobClient = backgroundJobClient;
        _dbContextFactory = dbContextFactory;
        _slotCacheService = slotCacheService;
        _slotAvailabilityCacheService = slotAvailabilityCacheService;
        _logger = logger;
    }

    public async Task<string> ScheduleReservedReleaseAsync(
        Guid slotId,
        TimeSpan holdWindow,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.SlotReservedReleaseJob(slotId);
        var jobId = _backgroundJobClient.Schedule<SlotLifecycleService>(
            service => service.ReleaseReservedSlotAsync(slotId, CancellationToken.None),
            holdWindow);

        await _slotCacheService.SetAsync(cacheKey, jobId, holdWindow.Add(TimeSpan.FromMinutes(5)), cancellationToken);
        return jobId;
    }

    public async Task CancelReservedReleaseAsync(Guid slotId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.SlotReservedReleaseJob(slotId);
        var jobId = await _slotCacheService.GetAsync(cacheKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(jobId))
        {
            return;
        }

        BackgroundJob.Delete(jobId);
        await _slotCacheService.RemoveAsync(cacheKey, cancellationToken);
    }

    public async Task ReleaseReservedSlotAsync(Guid slotId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var slot = await dbContext.AppointmentSlots.FirstOrDefaultAsync(x => x.SlotId == slotId, cancellationToken);
        if (slot is null || slot.Status != SlotStatus.Reserved)
        {
            return;
        }

        slot.Status = SlotStatus.Available;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await _slotAvailabilityCacheService.InvalidateBySlotDateAsync(slot.StartDateTime, cancellationToken);
            await TriggerSlotAvailableAutomationAsync(slot.SlotId, cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Reserved slot release conflicted for slotId {SlotId}.", slotId);
        }
    }

    public Task TriggerSlotAvailableAutomationAsync(Guid slotId, CancellationToken cancellationToken = default)
    {
        try
        {
            _backgroundJobClient.Enqueue<IPreferredSlotSwapJob>(
                job => job.ExecuteAsync(slotId, CancellationToken.None));

            _backgroundJobClient.Enqueue<IWaitlistAvailabilityJob>(
                job => job.ExecuteAsync(CancellationToken.None));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enqueue slot-available automation for slotId {SlotId}.", slotId);
        }

        return Task.CompletedTask;
    }
}
