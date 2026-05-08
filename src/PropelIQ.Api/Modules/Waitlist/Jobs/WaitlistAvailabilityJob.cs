using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Notifications.Adapters;
using PropelIQ.Api.Modules.Notifications.Services;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Waitlist.Entities;

namespace PropelIQ.Api.Modules.Waitlist.Jobs;

public interface IWaitlistAvailabilityJob
{
    Task ExecuteAsync(CancellationToken cancellationToken = default);
}

public sealed class WaitlistAvailabilityJob : IWaitlistAvailabilityJob
{
    private readonly PropelIQDbContext _dbContext;
    private readonly INotificationDispatchService _notificationDispatchService;
    private readonly ILogger<WaitlistAvailabilityJob> _logger;

    public WaitlistAvailabilityJob(
        PropelIQDbContext dbContext,
        INotificationDispatchService notificationDispatchService,
        ILogger<WaitlistAvailabilityJob> logger)
    {
        _dbContext = dbContext;
        _notificationDispatchService = notificationDispatchService;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var activeEntries = await _dbContext.WaitlistEntries
            .Include(entry => entry.Patient)
            .Where(entry => entry.Status == WaitlistEntryStatus.Active)
            .OrderBy(entry => entry.CreatedAtUtc)
            .ThenBy(entry => entry.WaitlistEntryId)
            .ToListAsync(cancellationToken);

        if (activeEntries.Count == 0)
        {
            return;
        }

        var minDate = activeEntries.Min(entry => entry.DesiredFromDate);
        var maxDate = activeEntries.Max(entry => entry.DesiredToDate);
        var fromUtc = DateTime.SpecifyKind(minDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(maxDate.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

        var availableSlots = await _dbContext.AppointmentSlots
            .AsNoTracking()
            .Where(slot => slot.Status == SlotStatus.Available)
            .Where(slot => slot.StartDateTime >= fromUtc && slot.StartDateTime < toExclusiveUtc)
            .OrderBy(slot => slot.StartDateTime)
            .ToListAsync(cancellationToken);

        foreach (var entry in activeEntries)
        {
            var matchingSlot = FindMatchingSlot(entry, availableSlots);
            if (matchingSlot is null)
            {
                continue;
            }

            var result = await _notificationDispatchService.SendWaitlistAvailabilityAsync(
                entry.Patient,
                entry,
                matchingSlot,
                cancellationToken);

            entry.LastNotificationAttemptAtUtc = DateTime.UtcNow;
            entry.LastNotificationSlotId = matchingSlot.SlotId;
            entry.NotificationAttemptCount += 1;

            _logger.LogInformation(
                "Waitlist notification processed for entry {WaitlistEntryId}, slot {SlotId}, success {Success}, status {Status}.",
                entry.WaitlistEntryId,
                matchingSlot.SlotId,
                result.Success,
                result.Status);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static AppointmentSlot? FindMatchingSlot(WaitlistEntry entry, IReadOnlyList<AppointmentSlot> availableSlots)
    {
        foreach (var slot in availableSlots)
        {
            var slotDate = DateOnly.FromDateTime(DateTime.SpecifyKind(slot.StartDateTime, DateTimeKind.Utc));
            if (slotDate < entry.DesiredFromDate || slotDate > entry.DesiredToDate)
            {
                continue;
            }

            if (entry.LastNotificationSlotId == slot.SlotId)
            {
                continue;
            }

            return slot;
        }

        return null;
    }
}