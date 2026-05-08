using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Exceptions;
using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public sealed class AuditService : IAuditService
{
    private const int MaxAttempts = 3;
    private static readonly TimeSpan[] Backoffs =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(2),
    ];

    private readonly IDbContextFactory<PropelIQDbContext> _contextFactory;
    private readonly ILogger<AuditService> _logger;

    public AuditService(
        IDbContextFactory<PropelIQDbContext> contextFactory,
        ILogger<AuditService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task LogAsync(AuditLogRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ActorUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ActorRole);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.EntityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.EntityId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SourceIPAddress);

        Exception? lastException = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var entry = new AuditLog
                {
                    ActorUserId = request.ActorUserId,
                    ActorRole = request.ActorRole,
                    Action = request.Action,
                    EntityType = request.EntityType,
                    EntityId = request.EntityId,
                    Timestamp = DateTime.UtcNow,
                    SourceIPAddress = request.SourceIPAddress,
                    AdditionalContext = request.AdditionalContext,
                };

                await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
                context.AuditLogs.Add(entry);
                await context.SaveChangesAsync(cancellationToken);

                _logger.LogDebug(
                    "Audit log written. Actor={ActorUserId} Action={Action} Entity={EntityType}/{EntityId}",
                    entry.ActorUserId,
                    entry.Action,
                    entry.EntityType,
                    entry.EntityId);

                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts)
            {
                lastException = ex;
                var delay = Backoffs[attempt - 1];
                _logger.LogDebug(ex, "Audit log attempt {Attempt} failed. Retrying in {DelayMs}ms.", attempt, delay.TotalMilliseconds);
                await Task.Delay(delay, cancellationToken);
            }
            catch (Exception ex)
            {
                lastException = ex;
            }
        }

        _logger.LogWarning(
            lastException,
            "Audit log INSERT failed after {MaxAttempts} attempts. Actor={ActorUserId} Action={Action}",
            MaxAttempts,
            request.ActorUserId,
            request.Action);

        throw new AuditLogException(
            $"Audit log INSERT failed after {MaxAttempts} attempts for action {request.Action} on {request.EntityType}/{request.EntityId}.",
            lastException!);
    }
}