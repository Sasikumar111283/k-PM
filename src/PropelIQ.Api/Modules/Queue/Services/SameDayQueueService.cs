using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.Queue.Entities;

namespace PropelIQ.Api.Modules.Queue.Services;

public interface ISameDayQueueService
{
    Task<SameDayQueueEntry> EnqueueAsync(
        string patientId,
        Guid appointmentId,
        Guid? slotId,
        DateOnly queueDate,
        string? actorUserId = null,
        string? actorRole = null,
        string? sourceIp = null,
        CancellationToken cancellationToken = default);
}

public sealed class SameDayQueueService : ISameDayQueueService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;

    public SameDayQueueService(
        PropelIQDbContext dbContext,
        IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<SameDayQueueEntry> EnqueueAsync(
        string patientId,
        Guid appointmentId,
        Guid? slotId,
        DateOnly queueDate,
        string? actorUserId = null,
        string? actorRole = null,
        string? sourceIp = null,
        CancellationToken cancellationToken = default)
    {
        var currentMaxPosition = await _dbContext.SameDayQueueEntries
            .Where(entry => entry.QueueDate == queueDate && entry.Status == SameDayQueueStatus.Active)
            .Select(entry => (int?)entry.QueuePosition)
            .MaxAsync(cancellationToken);

        var entry = new SameDayQueueEntry
        {
            QueueEntryId = Guid.NewGuid(),
            PatientId = patientId,
            AppointmentId = appointmentId,
            SlotId = slotId,
            QueueDate = queueDate,
            QueuePosition = (currentMaxPosition ?? 0) + 1,
            Status = SameDayQueueStatus.Active,
            CreatedAtUtc = DateTime.UtcNow,
        };

        _dbContext.SameDayQueueEntries.Add(entry);

        if (!string.IsNullOrWhiteSpace(actorUserId)
            && !string.IsNullOrWhiteSpace(actorRole)
            && !string.IsNullOrWhiteSpace(sourceIp))
        {
            _auditLogService.AddQueueAddAudit(
                actorUserId,
                actorRole,
                sourceIp,
                entry.QueueEntryId,
                patientId,
                entry.QueuePosition);
        }

        return entry;
    }
}
