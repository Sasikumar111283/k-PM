using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Waitlist.Entities;
using PropelIQ.Api.Modules.Waitlist.Models;

namespace PropelIQ.Api.Modules.Waitlist.Services;

public interface IWaitlistService
{
    Task<WaitlistEntryResponse> EnrollAsync(
        string patientId,
        WaitlistEnrollRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WaitlistEntryResponse>> ListAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    Task<WaitlistRemovalResponse> RemoveAsync(
        string patientId,
        Guid waitlistEntryId,
        CancellationToken cancellationToken = default);
}

public sealed class WaitlistService : IWaitlistService
{
    private readonly PropelIQDbContext _dbContext;

    public WaitlistService(PropelIQDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WaitlistEntryResponse> EnrollAsync(
        string patientId,
        WaitlistEnrollRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingEntry = await _dbContext.WaitlistEntries
            .FirstOrDefaultAsync(
                entry => entry.PatientId == patientId
                    && entry.Status == WaitlistEntryStatus.Active
                    && entry.DesiredFromDate == request.FromDate
                    && entry.DesiredToDate == request.ToDate
                    && entry.AppointmentType == request.AppointmentType,
                cancellationToken);

        if (existingEntry is not null)
        {
            return await BuildResponseAsync(existingEntry.WaitlistEntryId, cancellationToken);
        }

        var entry = new WaitlistEntry
        {
            WaitlistEntryId = Guid.NewGuid(),
            PatientId = patientId,
            DesiredFromDate = request.FromDate,
            DesiredToDate = request.ToDate,
            AppointmentType = request.AppointmentType,
            Status = WaitlistEntryStatus.Active,
            CreatedAtUtc = DateTime.UtcNow,
        };

        _dbContext.WaitlistEntries.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(entry.WaitlistEntryId, cancellationToken);
    }

    public async Task<IReadOnlyList<WaitlistEntryResponse>> ListAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        var patientEntries = await _dbContext.WaitlistEntries
            .AsNoTracking()
            .Where(entry => entry.PatientId == patientId && entry.Status == WaitlistEntryStatus.Active)
            .OrderBy(entry => entry.CreatedAtUtc)
            .ThenBy(entry => entry.WaitlistEntryId)
            .ToListAsync(cancellationToken);

        if (patientEntries.Count == 0)
        {
            return [];
        }

        var activeEntries = await _dbContext.WaitlistEntries
            .AsNoTracking()
            .Where(entry => entry.Status == WaitlistEntryStatus.Active)
            .OrderBy(entry => entry.CreatedAtUtc)
            .ThenBy(entry => entry.WaitlistEntryId)
            .ToListAsync(cancellationToken);

        return patientEntries
            .Select(entry => MapToResponse(entry, ComputePosition(entry, activeEntries)))
            .ToArray();
    }

    public async Task<WaitlistRemovalResponse> RemoveAsync(
        string patientId,
        Guid waitlistEntryId,
        CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.WaitlistEntries
            .FirstOrDefaultAsync(
                candidate => candidate.WaitlistEntryId == waitlistEntryId
                    && candidate.PatientId == patientId
                    && candidate.Status == WaitlistEntryStatus.Active,
                cancellationToken);

        if (entry is null)
        {
            return new WaitlistRemovalResponse(
                Success: false,
                Code: "WAITLIST_ENTRY_NOT_FOUND",
                Message: "Waitlist entry was not found.",
                WaitlistEntryId: waitlistEntryId);
        }

        entry.Status = WaitlistEntryStatus.Removed;
        entry.RemovedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new WaitlistRemovalResponse(
            Success: true,
            Code: "WAITLIST_ENTRY_REMOVED",
            Message: "Waitlist entry removed.",
            WaitlistEntryId: waitlistEntryId);
    }

    private async Task<WaitlistEntryResponse> BuildResponseAsync(Guid waitlistEntryId, CancellationToken cancellationToken)
    {
        var entry = await _dbContext.WaitlistEntries
            .AsNoTracking()
            .FirstAsync(candidate => candidate.WaitlistEntryId == waitlistEntryId, cancellationToken);

        var activeEntries = await _dbContext.WaitlistEntries
            .AsNoTracking()
            .Where(candidate => candidate.Status == WaitlistEntryStatus.Active)
            .OrderBy(candidate => candidate.CreatedAtUtc)
            .ThenBy(candidate => candidate.WaitlistEntryId)
            .ToListAsync(cancellationToken);

        return MapToResponse(entry, ComputePosition(entry, activeEntries));
    }

    private static WaitlistEntryResponse MapToResponse(WaitlistEntry entry, int position)
    {
        return new WaitlistEntryResponse(
            WaitlistEntryId: entry.WaitlistEntryId,
            FromDate: entry.DesiredFromDate,
            ToDate: entry.DesiredToDate,
            AppointmentType: entry.AppointmentType.ToString(),
            Status: entry.Status.ToString(),
            Position: position,
            CreatedAtUtc: DateTime.SpecifyKind(entry.CreatedAtUtc, DateTimeKind.Utc),
            LastNotificationAttemptAtUtc: entry.LastNotificationAttemptAtUtc is null
                ? null
                : DateTime.SpecifyKind(entry.LastNotificationAttemptAtUtc.Value, DateTimeKind.Utc),
            LastNotificationSlotId: entry.LastNotificationSlotId,
            NotificationAttemptCount: entry.NotificationAttemptCount);
    }

    private static int ComputePosition(WaitlistEntry targetEntry, IReadOnlyList<WaitlistEntry> activeEntries)
    {
        return activeEntries.Count(candidate =>
            candidate.AppointmentType == targetEntry.AppointmentType
            && candidate.DesiredFromDate <= targetEntry.DesiredToDate
            && candidate.DesiredToDate >= targetEntry.DesiredFromDate
            && candidate.Status == WaitlistEntryStatus.Active
            && (candidate.CreatedAtUtc < targetEntry.CreatedAtUtc
                || (candidate.CreatedAtUtc == targetEntry.CreatedAtUtc
                    && candidate.WaitlistEntryId.CompareTo(targetEntry.WaitlistEntryId) <= 0)));
    }
}