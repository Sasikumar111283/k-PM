using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Audit.Models;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;
using System.Text.Json;

namespace PropelIQ.Api.Modules.Audit.Services;

/// <summary>
/// Service for audit log operations with fail-closed persistence semantics.
/// Ensures every audit entry write succeeds; failures propagate as exceptions (HTTP 500).
///
/// Compliance: FR-005, FR-043, FR-044, NFR-010 (audit enforcement)
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Records a PHI view/create/update action.
    /// Generic method for middleware-captured PHI access events.
    /// </summary>
    Task<bool> AddPhiAccessAuditAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        AuditAction action,
        string entityType,
        string entityId,
        string? additionalContext = null,
        CancellationToken cancellationToken = default);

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

    void AddAppointmentCheckInAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid appointmentId,
        string patientId,
        DateTime arrivedAtUtc,
        bool isLateArrival,
        string? lateArrivalNote);

    /// <summary>
    /// Persists all pending audit entries to the database.
    /// Fail-closed: Throws exception if persistence fails (no retry, no fallback).
    /// 
    /// This method must be called after all audit entries are added via Add* methods.
    /// Failures are logged structured and propagated to middleware/caller.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a paginated, filtered list of audit log entries for admin review.
    /// Implements FR-043 (audit log viewer) and FR-044 (audit log filtering).
    /// </summary>
    Task<AuditLogPagedResponse> QueryAsync(
        int page,
        int pageSize,
        DateTime? fromUtc,
        DateTime? toUtc,
        string? actorRole,
        string? action,
        string? entityId,
        CancellationToken cancellationToken = default);
}

public sealed class AuditLogService : IAuditLogService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(PropelIQDbContext dbContext, ILogger<AuditLogService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<bool> AddPhiAccessAuditAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        AuditAction action,
        string entityType,
        string entityId,
        string? additionalContext = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var auditLog = new AuditLog
            {
                AuditId = Guid.NewGuid(),
                ActorUserId = actorUserId,
                ActorRole = actorRole,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Timestamp = DateTime.UtcNow,
                SourceIPAddress = sourceIp,
                AdditionalContext = additionalContext,
            };

            _dbContext.AuditLogs.Add(auditLog);

            // Persist immediately (fail-closed)
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "PHI access audit recorded: Actor={ActorUserId}, Role={ActorRole}, Action={Action}, Entity={EntityType}/{EntityId}, IP={SourceIP}",
                actorUserId, actorRole, action, entityType, entityId, sourceIp);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to persist PHI access audit: Actor={ActorUserId}, Action={Action}, Entity={EntityType}/{EntityId}. " +
                "Error: {ErrorMessage}",
                actorUserId, action, entityType, entityId, ex.Message);

            // Fail-closed: throw and let middleware/caller handle
            throw new InvalidOperationException(
                $"Audit log persistence failed for {action} on {entityType}/{entityId}. " +
                "PHI access denied due to audit infrastructure failure.", ex);
        }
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
            AdditionalContext = JsonSerializer.Serialize(new
            {
                eventType = "QUEUE_ADD",
                patientId,
                queuePosition,
            }),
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
            AdditionalContext = JsonSerializer.Serialize(new
            {
                eventType = "QUEUE_REORDER",
                patientId,
                fromPosition,
                toPosition,
            }),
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
            AdditionalContext = JsonSerializer.Serialize(new
            {
                eventType = "QUEUE_REMOVE",
                patientId,
                removedPosition,
                reasonCode = string.IsNullOrWhiteSpace(reasonCode) ? null : reasonCode.Trim(),
            }),
        });
    }

    public void AddAppointmentCheckInAudit(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid appointmentId,
        string patientId,
        DateTime arrivedAtUtc,
        bool isLateArrival,
        string? lateArrivalNote)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            AuditId = Guid.NewGuid(),
            ActorUserId = actorUserId,
            ActorRole = actorRole,
            Action = AuditAction.CheckIn,
            EntityType = "Appointment",
            EntityId = appointmentId.ToString(),
            Timestamp = arrivedAtUtc,
            SourceIPAddress = sourceIp,
            AdditionalContext = JsonSerializer.Serialize(new
            {
                eventType = "CHECKIN",
                patientId,
                appointmentId,
                arrivedAtUtc,
                isLateArrival,
                lateArrivalNote,
            }),
        });
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var changeCount = await _dbContext.SaveChangesAsync(cancellationToken);
            
            if (changeCount > 0)
            {
                _logger.LogInformation("Persisted {AuditEntryCount} audit log entries", changeCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Audit log persistence failed. Error: {ErrorMessage}", ex.Message);

            // Fail-closed: throw and let caller handle
            throw new InvalidOperationException(
                "Failed to persist audit logs. Audit infrastructure failure detected.", ex);
        }
    }

    public async Task<AuditLogPagedResponse> QueryAsync(
        int page,
        int pageSize,
        DateTime? fromUtc,
        DateTime? toUtc,
        string? actorRole,
        string? action,
        string? entityId,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.AuditLogs.AsNoTracking();

        if (fromUtc.HasValue)
            query = query.Where(a => a.Timestamp >= fromUtc.Value);

        if (toUtc.HasValue)
            query = query.Where(a => a.Timestamp <= toUtc.Value);

        if (!string.IsNullOrWhiteSpace(actorRole))
            query = query.Where(a => a.ActorRole == actorRole);

        if (!string.IsNullOrWhiteSpace(action) && Enum.TryParse<AuditAction>(action, ignoreCase: true, out var parsedAction))
            query = query.Where(a => a.Action == parsedAction);

        if (!string.IsNullOrWhiteSpace(entityId))
            query = query.Where(a => a.EntityId == entityId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogItemResponse(
                a.AuditId,
                a.ActorUserId,
                a.ActorRole,
                a.Action.ToString(),
                a.EntityType,
                a.EntityId,
                a.Timestamp,
                a.SourceIPAddress,
                a.AdditionalContext))
            .ToListAsync(cancellationToken);

        return new AuditLogPagedResponse(items, totalCount, page, pageSize);
    }
}
