using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Queue.Contracts;
using PropelIQ.Api.Modules.Queue.Entities;

namespace PropelIQ.Api.Modules.Queue.Queries;

public interface IGetSameDayQueueQuery
{
    Task<IReadOnlyList<SameDayQueueItemResponse>> ExecuteAsync(
        DateOnly queueDate,
        CancellationToken cancellationToken = default);
}

public sealed class GetSameDayQueueQuery : IGetSameDayQueueQuery
{
    private readonly PropelIQDbContext _dbContext;

    public GetSameDayQueueQuery(PropelIQDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SameDayQueueItemResponse>> ExecuteAsync(
        DateOnly queueDate,
        CancellationToken cancellationToken = default)
    {
        var rows = await (
            from queueEntry in _dbContext.SameDayQueueEntries.AsNoTracking()
            join patient in _dbContext.Users.AsNoTracking() on queueEntry.PatientId equals patient.Id
            join appointment in _dbContext.Appointments.AsNoTracking() on queueEntry.AppointmentId equals appointment.AppointmentId
            where queueEntry.QueueDate == queueDate
                && queueEntry.Status == SameDayQueueStatus.Active
            orderby queueEntry.QueuePosition, queueEntry.CreatedAtUtc, queueEntry.QueueEntryId
            select new SameDayQueueItemResponse(
                queueEntry.QueueEntryId,
                queueEntry.AppointmentId,
                queueEntry.PatientId,
                BuildPatientName(patient.FirstName, patient.LastName),
                appointment.AppointmentType.ToString(),
                queueEntry.QueuePosition,
                queueEntry.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return rows;
    }

    private static string BuildPatientName(string firstName, string lastName)
    {
        return string.Join(' ', [firstName.Trim(), lastName.Trim()]).Trim();
    }
}
