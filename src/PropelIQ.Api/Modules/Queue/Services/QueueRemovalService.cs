using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Audit.Services;
using PropelIQ.Api.Modules.Queue.Contracts;
using PropelIQ.Api.Modules.Queue.Entities;

namespace PropelIQ.Api.Modules.Queue.Services;

public interface IQueueRemovalService
{
    Task<QueueRemovalResponse> RemoveAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        RemoveQueueItemRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class QueueRemovalService : IQueueRemovalService
{
    private const int MaxRetries = 2;

    private readonly PropelIQDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<QueueRemovalService> _logger;

    public QueueRemovalService(
        PropelIQDbContext dbContext,
        IAuditLogService auditLogService,
        ILogger<QueueRemovalService> logger)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<QueueRemovalResponse> RemoveAsync(
        string actorUserId,
        string actorRole,
        string sourceIp,
        Guid queueEntryId,
        RemoveQueueItemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.ConfirmRemoval
            || !string.Equals(
                request.ConfirmationToken,
                RemoveQueueItemRequest.RequiredConfirmationToken,
                StringComparison.Ordinal))
        {
            return new QueueRemovalResponse(
                Success: false,
                Code: "QUEUE_REMOVE_CONFIRMATION_REQUIRED",
                Message: "Explicit removal confirmation is required.",
                QueueEntryId: queueEntryId,
                RemovedPosition: 0,
                NoOp: false);
        }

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
                    return new QueueRemovalResponse(
                        Success: false,
                        Code: "QUEUE_ENTRY_NOT_FOUND",
                        Message: "Queue entry was not found.",
                        QueueEntryId: queueEntryId,
                        RemovedPosition: 0,
                        NoOp: false);
                }

                var removedPosition = entry.QueuePosition;

                entry.Status = SameDayQueueStatus.Removed;

                var entriesAfterRemoved = await _dbContext.SameDayQueueEntries
                    .Where(item => item.QueueDate == entry.QueueDate)
                    .Where(item => item.Status == SameDayQueueStatus.Active)
                    .Where(item => item.QueuePosition > removedPosition)
                    .OrderBy(item => item.QueuePosition)
                    .ToListAsync(cancellationToken);

                foreach (var activeEntry in entriesAfterRemoved)
                {
                    activeEntry.QueuePosition -= 1;
                }

                _auditLogService.AddQueueRemoveAudit(
                    actorUserId,
                    actorRole,
                    sourceIp,
                    entry.QueueEntryId,
                    entry.PatientId,
                    removedPosition,
                    request.ReasonCode);

                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new QueueRemovalResponse(
                    Success: true,
                    Code: "QUEUE_REMOVED",
                    Message: "Queue entry removed.",
                    QueueEntryId: queueEntryId,
                    RemovedPosition: removedPosition,
                    NoOp: false);
            }
            catch (DbUpdateConcurrencyException ex) when (attempt < MaxRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "Queue removal concurrency conflict for queueEntryId {QueueEntryId}. Retrying.", queueEntryId);
                _dbContext.ChangeTracker.Clear();
            }
            catch (DbUpdateException ex) when (attempt < MaxRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "Queue removal update failed for queueEntryId {QueueEntryId}. Retrying.", queueEntryId);
                _dbContext.ChangeTracker.Clear();
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        return new QueueRemovalResponse(
            Success: false,
            Code: "QUEUE_REMOVE_FAILED",
            Message: "Queue removal could not be completed.",
            QueueEntryId: queueEntryId,
            RemovedPosition: 0,
            NoOp: false);
    }
}
