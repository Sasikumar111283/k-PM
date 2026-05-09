using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.Audit.Services;

public interface IAuditLogService
{
    void AddQueueAddAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        string patientId,
        int queuePosition);

    void AddQueueReorderAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        string patientId,
        int fromPosition,
        int toPosition);

    void AddQueueRemoveAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        string patientId,
        int removedPosition,
        string? reasonCode);
}

public sealed class AuditLogService : IAuditLogService
{
    private readonly PropelIQDbContext _dbContext;

    public AuditLogService(PropelIQDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void AddQueueAddAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        string patientId,
        int queuePosition)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            AuditId = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActorRole = actorRole,
            Action = AuditAction.Create,
            EntityType = "SameDayQueueEntry",
            EntityId = queueEntryId.ToString(),
            Timestamp = DateTime.UtcNow,
            SourceIPAddress = sourceIp,
            AdditionalContext = $"QUEUE_ADD;PatientId={patientId};QueuePosition={queuePosition}",
        });
    }

    public void AddQueueReorderAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        string patientId,
        int fromPosition,
        int toPosition)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            AuditId = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActorRole = actorRole,
            Action = AuditAction.Update,
            EntityType = "SameDayQueueEntry",
            EntityId = queueEntryId.ToString(),
            Timestamp = DateTime.UtcNow,
            SourceIPAddress = sourceIp,
            AdditionalContext = $"QUEUE_REORDER;PatientId={patientId};From={fromPosition};To={toPosition}",
        });
    }

    public void AddQueueRemoveAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        string patientId,
        int removedPosition,
        string? reasonCode)
    {
        var reasonSegment = string.IsNullOrWhiteSpace(reasonCode)
            ? string.Empty
            : $";ReasonCode={reasonCode.Trim()}";

        _dbContext.AuditLogs.Add(new AuditLog
        {
            AuditId = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActorRole = actorRole,
            Action = AuditAction.Delete,
            EntityType = "SameDayQueueEntry",
            EntityId = queueEntryId.ToString(),
            Timestamp = DateTime.UtcNow,
            SourceIPAddress = sourceIp,
            AdditionalContext = $"QUEUE_REMOVE;PatientId={patientId};From={removedPosition}{reasonSegment}",
        });
    }
}
