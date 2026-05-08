using System.Text.Json;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.Swap.Services;

public interface IStaffAlertService
{
    Task RecordSwapConflictAsync(
        Guid preferredSlotId,
        Guid? appointmentId,
        string reason,
        CancellationToken cancellationToken = default);
}

public sealed class StaffAlertService : IStaffAlertService
{
    private readonly PropelIQDbContext _dbContext;
    private readonly ILogger<StaffAlertService> _logger;

    public StaffAlertService(
        PropelIQDbContext dbContext,
        ILogger<StaffAlertService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task RecordSwapConflictAsync(
        Guid preferredSlotId,
        Guid? appointmentId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var context = JsonSerializer.Serialize(new
        {
            reason,
            preferredSlotId,
            appointmentId,
        });

        _dbContext.AuditLogs.Add(new AuditLog
        {
            AuditId = Guid.NewGuid(),
            ActorUserId = "system",
            ActorRole = "System",
            Action = AuditAction.Swap,
            EntityType = "PreferredSlotSwapConflict",
            EntityId = preferredSlotId.ToString(),
            Timestamp = DateTime.UtcNow,
            SourceIPAddress = "system",
            AdditionalContext = context,
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogWarning(
            "Preferred-slot swap escalated for slot {PreferredSlotId}. Appointment {AppointmentId}. Reason {Reason}.",
            preferredSlotId,
            appointmentId,
            reason);
    }
}