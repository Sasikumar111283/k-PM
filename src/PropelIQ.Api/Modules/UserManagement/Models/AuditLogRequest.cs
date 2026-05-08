using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record AuditLogRequest(
    string ActorUserId,
    string ActorRole,
    AuditAction Action,
    string EntityType,
    string EntityId,
    string SourceIPAddress,
    string? AdditionalContext = null
);