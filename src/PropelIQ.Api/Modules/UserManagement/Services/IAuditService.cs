using PropelIQ.Api.Modules.UserManagement.Models;

namespace PropelIQ.Api.Modules.UserManagement.Services;

public interface IAuditService
{
    Task LogAsync(AuditLogRequest request, CancellationToken cancellationToken = default);
}