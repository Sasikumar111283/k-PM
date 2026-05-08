using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Models;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface ISlotSearchService
{
    Task<IReadOnlyList<SlotSearchItemResponse>> SearchAvailableSlotsAsync(
        SlotSearchRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class SlotSearchService : ISlotSearchService
{
    private readonly PropelIQDbContext _dbContext;

    public SlotSearchService(PropelIQDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SlotSearchItemResponse>> SearchAvailableSlotsAsync(
        SlotSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = DateTime.SpecifyKind(
            request.FromDate.ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Utc);
        var toExclusiveUtc = DateTime.SpecifyKind(
            request.ToDate.AddDays(1).ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Utc);
        var requestedType = request.AppointmentType ?? AppointmentType.InPerson;

        return await _dbContext.AppointmentSlots
            .AsNoTracking()
            .Where(slot => slot.Status == SlotStatus.Available)
            .Where(slot => slot.StartDateTime >= fromUtc && slot.StartDateTime < toExclusiveUtc)
            .OrderBy(slot => slot.StartDateTime)
            .Select(slot => new SlotSearchItemResponse(
                SlotId: slot.SlotId,
                StartDateTimeUtc: DateTime.SpecifyKind(slot.StartDateTime, DateTimeKind.Utc),
                EndDateTimeUtc: DateTime.SpecifyKind(slot.EndDateTime, DateTimeKind.Utc),
                AppointmentType: requestedType))
            .ToListAsync(cancellationToken);
    }
}
