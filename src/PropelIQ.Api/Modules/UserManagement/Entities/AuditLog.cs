using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.UserManagement.Entities;

public class AuditLog
{
    public Guid AuditId { get; set; } = Guid.NewGuid();

    // Intentionally not a FK to preserve immutable actor identity in historical logs.
    public string ActorUserId { get; set; } = string.Empty;

    public string ActorRole { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string SourceIPAddress { get; set; } = string.Empty;
    public string? AdditionalContext { get; set; }
}