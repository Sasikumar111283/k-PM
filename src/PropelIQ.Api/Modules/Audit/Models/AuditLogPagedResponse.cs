namespace PropelIQ.Api.Modules.Audit.Models;

public sealed record AuditLogItemResponse(
    Guid AuditId,
    string ActorUserId,
    string ActorRole,
    string Action,
    string EntityType,
    string EntityId,
    DateTime Timestamp,
    string SourceIPAddress,
    string? AdditionalContext);

public sealed record AuditLogPagedResponse(
    IReadOnlyList<AuditLogItemResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
