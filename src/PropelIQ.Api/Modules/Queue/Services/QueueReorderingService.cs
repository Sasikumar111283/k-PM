using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.Queue.Contracts;
using PropelIQ.Api.Modules.Queue.Entities;

namespace PropelIQ.Api.Modules.Queue.Services;

public interface IQueueReorderingService
{
    Task<QueueReorderResponse> ReorderAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        ReorderQueueItemRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class QueueReorderingService : IQueueReorderingService
{
    private const int MaxRetries = 2;

    private readonly PropelIQDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<QueueReorderingService> _logger;

    public QueueReorderingService(
        PropelIQDbContext dbContext,
        IAuditLogService auditLogService,
        ILogger<QueueReorderingService> logger)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<QueueReorderResponse> ReorderAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        ReorderQueueItemRequest request,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var entry = await _dbContext.SameDayQueueEntries
                    .FirstOrDefaultAsync(
                        item => item.QueueEntryId == queueEntryId && item.Status == SameDayQueueStatus.Active,
                        cancellationToken);

                if (entry is null)
                {
                    return new QueueReorderResponse(
                        Success: false,
                        Code: "QUEUE_ENTRY_NOT_FOUND",
                        Message: "Queue entry was not found.",
                        QueueEntryId: queueEntryId,
                        PreviousPosition: 0,
                        CurrentPosition: 0,
                        NoOp: false);
                }

                var previousPosition = entry.QueuePosition;
                var targetPosition = request.Direction == QueueMoveDirection.Up
                    ? previousPosition - 1
                    : previousPosition + 1;

                if (targetPosition <= 0)
                {
                    return new QueueReorderResponse(
                        Success: true,
                        Code: "QUEUE_REORDER_NOOP",
                        Message: "Queue position is already at boundary.",
                        QueueEntryId: queueEntryId,
                        PreviousPosition: previousPosition,
                        CurrentPosition: previousPosition,
                        NoOp: true);
                }

                var neighbor = await _dbContext.SameDayQueueEntries
                    .FirstOrDefaultAsync(
                        item => item.QueueDate == entry.QueueDate
                            && item.Status == SameDayQueueStatus.Active
                            && item.QueuePosition == targetPosition,
                        cancellationToken);

                if (neighbor is null)
                {
                    return new QueueReorderResponse(
                        Success: true,
                        Code: "QUEUE_REORDER_NOOP",
                        Message: "Queue position is already at boundary.",
                        QueueEntryId: queueEntryId,
                        PreviousPosition: previousPosition,
                        CurrentPosition: previousPosition,
                        NoOp: true);
                }

                neighbor.QueuePosition = previousPosition;
                entry.QueuePosition = targetPosition;

                _auditLogService.AddQueueReorderAudit(
                    actorUserId,
                    actorRole,
                    sourceIp,
                    entry.QueueEntryId,
                    entry.PatientId,
                    previousPosition,
                    targetPosition);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new QueueReorderResponse(
                    Success: true,
                    Code: "QUEUE_REORDERED",
                    Message: "Queue entry position updated.",
                    QueueEntryId: queueEntryId,
                    PreviousPosition: previousPosition,
                    CurrentPosition: targetPosition,
                    NoOp: false);
            }
            catch (DbUpdateConcurrencyException ex) when (attempt < MaxRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "Queue reorder conflict detected for queueEntryId {QueueEntryId}. Retrying.", queueEntryId);
                _dbContext.ChangeTracker.Clear();
            }
            catch (DbUpdateException ex) when (attempt < MaxRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "Queue reorder update failed for queueEntryId {QueueEntryId}. Retrying.", queueEntryId);
                _dbContext.ChangeTracker.Clear();
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        return new QueueReorderResponse(
            Success: false,
            Code: "QUEUE_REORDER_FAILED",
            Message: "Queue reorder could not be completed.",
            QueueEntryId: queueEntryId,
            PreviousPosition: 0,
            CurrentPosition: 0,
            NoOp: false);
    }
}
