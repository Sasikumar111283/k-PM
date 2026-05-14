# Bug Fix Task – bug_audit_log_404

## Bug Report Reference
- **Bug ID**: bug_audit_log_404
- **Source**: User report — `GET http://localhost:5194/api/v1/admin/audit-logs?page=1&pageSize=20` returns 404
- **Mode**: New file creation

---

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Core admin feature broken — SCR-022 Audit Log Viewer is completely non-functional
- **Affected Version**: Current HEAD
- **Environment**: Development — `http://localhost:5194`, ASP.NET Core 8, PostgreSQL 18

### Steps to Reproduce
1. Sign in as Admin (`admin@propeliq.dev` / `Admin@12345!`)
2. Navigate to `/admin/audit-log`
3. Page calls `GET /api/v1/admin/audit-logs?page=1&pageSize=20`
4. **Expected**: 200 JSON response with `{ items, totalCount, page, pageSize }`
5. **Actual**: 404 Not Found — ASP.NET Core routing returns no matching endpoint

**Error Output**:
```text
HTTP 404 Not Found
GET /api/v1/admin/audit-logs?page=1&pageSize=20
```

### Root Cause Analysis
- **File**: `src/PropelIQ.Api/Modules/Audit/` — directory has no `Controllers/` subdirectory
- **Component**: Audit module
- **Function**: N/A — endpoint does not exist
- **Cause**:
  1. **Immediate trigger**: ASP.NET Core routing scans all registered controllers and finds no `[Route("api/v1/admin/audit-logs")]` attribute → returns 404.
  2. **Underlying cause**: The `AdminAuditLogController` was never implemented. The Audit module only has write-side infrastructure (`IAuditLogService` with `Add*` and `SaveChangesAsync` methods). There is no `QueryAsync` or paginated read method on the service, and no controller exposing it.
  3. **Why not caught earlier**: The frontend (`auditLogApi.ts`, `AuditLogPage.tsx`, `AuditLogTable.tsx`) was built in anticipation of this API, but the backend implementation of the read endpoint (FR-043, FR-044) was deferred and never delivered.

### Impact Assessment
- **Affected Features**: SCR-022 Admin Audit Log Viewer — completely non-functional
- **User Impact**: Admin users cannot view any audit records via the UI (100% of Admin users)
- **Data Integrity Risk**: No — data is being written correctly; only the read path is missing
- **Security Implications**: None introduced by the bug; the fix must enforce `[Authorize(Roles = "Admin")]` to prevent unauthorized access to sensitive audit data

---

## Fix Overview

Implement the missing read-side of the Audit module:
1. Add `QueryAsync` to `IAuditLogService` and implement it in `AuditLogService` using EF Core paginated LINQ over the existing `AuditLogs` DbSet.
2. Add a response model `AuditLogPagedResponse` to the Audit module.
3. Create `AdminAuditLogController` with `GET api/v1/admin/audit-logs` endpoint supporting pagination and all filters expected by the frontend.

No frontend changes, no migrations, no new DB tables required.

---

## Fix Dependencies
- `PropelIQDbContext.AuditLogs` DbSet — already exists
- `AuditLog` entity — already exists at `src/PropelIQ.Api/Modules/UserManagement/Entities/AuditLog.cs`
- `AuditAction` enum — already exists at `src/PropelIQ.Api/Modules/UserManagement/Enums/AuditAction.cs`
- `IAuditLogService` DI registration — already registered (used by other services)

---

## Impacted Components

### Backend — Audit Module
- `src/PropelIQ.Api/Modules/Audit/Services/AuditLogService.cs` — **MODIFY**: extend interface + implementation with `QueryAsync`
- `src/PropelIQ.Api/Modules/Audit/Models/AuditLogPagedResponse.cs` — **CREATE**: response DTO
- `src/PropelIQ.Api/Modules/Audit/Controllers/AdminAuditLogController.cs` — **CREATE**: new controller

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/Modules/Audit/Services/AuditLogService.cs` | Add `QueryAsync(AuditLogQueryParameters, CancellationToken)` to interface and implementation |
| CREATE | `src/PropelIQ.Api/Modules/Audit/Models/AuditLogPagedResponse.cs` | Paginated response DTO: `Items`, `TotalCount`, `Page`, `PageSize` |
| CREATE | `src/PropelIQ.Api/Modules/Audit/Controllers/AdminAuditLogController.cs` | GET `api/v1/admin/audit-logs` with query params, Admin-only authorization |

---

## Implementation Plan

### Step 1 — Add `AuditLogPagedResponse` model

Create `src/PropelIQ.Api/Modules/Audit/Models/AuditLogPagedResponse.cs`:

```csharp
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
```

### Step 2 — Extend `IAuditLogService` with `QueryAsync`

Add to the interface in `AuditLogService.cs`:

```csharp
Task<AuditLogPagedResponse> QueryAsync(
    int page,
    int pageSize,
    DateTime? fromUtc,
    DateTime? toUtc,
    string? actorRole,
    string? action,
    string? entityId,
    CancellationToken cancellationToken = default);
```

Implement in `AuditLogService`:

```csharp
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
    // Clamp pagination
    page = Math.Max(1, page);
    pageSize = Math.Clamp(pageSize, 1, 100);

    var query = _dbContext.AuditLogs.AsNoTracking();

    if (fromUtc.HasValue)
        query = query.Where(a => a.Timestamp >= fromUtc.Value);

    if (toUtc.HasValue)
        query = query.Where(a => a.Timestamp <= toUtc.Value);

    if (!string.IsNullOrWhiteSpace(actorRole))
        query = query.Where(a => a.ActorRole == actorRole);

    if (!string.IsNullOrWhiteSpace(action) && Enum.TryParse<AuditAction>(action, true, out var parsedAction))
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
```

### Step 3 — Create `AdminAuditLogController`

Create `src/PropelIQ.Api/Modules/Audit/Controllers/AdminAuditLogController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Audit.Services;

namespace PropelIQ.Api.Modules.Audit.Controllers;

[ApiController]
[Route("api/v1/admin/audit-logs")]
[Authorize(Roles = "Admin")]
public sealed class AdminAuditLogController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;

    public AdminAuditLogController(IAuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] string? actorRole = null,
        [FromQuery] string? action = null,
        [FromQuery] string? entityId = null,
        CancellationToken cancellationToken = default)
    {
        if (fromUtc.HasValue && toUtc.HasValue && fromUtc.Value > toUtc.Value)
        {
            return BadRequest(new { code = "INVALID_DATE_RANGE", message = "fromUtc must be before toUtc." });
        }

        var result = await _auditLogService.QueryAsync(
            page, pageSize, fromUtc, toUtc, actorRole, action, entityId, cancellationToken);

        return Ok(result);
    }
}
```

---

## Regression Prevention Strategy
- [ ] Verify `GET /api/v1/admin/audit-logs?page=1&pageSize=20` returns 200 with correct shape
- [ ] Verify unauthenticated request returns 401
- [ ] Verify Patient/Staff token returns 403
- [ ] Verify `fromUtc > toUtc` returns 400 with descriptive error
- [ ] Verify `actorRole` filter returns only matching records
- [ ] Verify `action` filter (case-insensitive) returns only matching records
- [ ] Verify `pageSize=0` is clamped to 1; `pageSize=200` is clamped to 100
- [ ] Verify empty `AuditLogs` table returns `{ items: [], totalCount: 0 }` (not 404/500)

---

## Rollback Procedure
1. Delete `src/PropelIQ.Api/Modules/Audit/Controllers/AdminAuditLogController.cs`
2. Remove `QueryAsync` method from `IAuditLogService` interface and `AuditLogService` implementation
3. Delete `src/PropelIQ.Api/Modules/Audit/Models/AuditLogPagedResponse.cs`
4. `dotnet build` — verify no compile errors
5. No DB rollback needed (no migrations added)

---

## Build Commands
```powershell
cd src/PropelIQ.Api
dotnet build --no-restore
dotnet run
```

**Smoke test**:
```powershell
# Replace <TOKEN> with a valid Admin JWT from login
Invoke-RestMethod -Uri "http://localhost:5194/api/v1/admin/audit-logs?page=1&pageSize=20" `
  -Headers @{ Authorization = "Bearer <TOKEN>" }
```

---

## Implementation Validation Strategy
- [ ] 404 no longer returned for `GET /api/v1/admin/audit-logs`
- [ ] SCR-022 Audit Log Viewer page loads and displays records
- [ ] Pagination controls work (next/prev page)
- [ ] Filters (role, action, date range, entityId) correctly narrow results
- [ ] Build compiles with zero new errors

## Implementation Checklist
- [ ] Create `AuditLogPagedResponse.cs` with `AuditLogItemResponse` and `AuditLogPagedResponse` records
- [ ] Add `QueryAsync(...)` to `IAuditLogService` interface
- [ ] Implement `QueryAsync(...)` in `AuditLogService` with EF Core LINQ, pagination, and filters
- [ ] Add `using Microsoft.EntityFrameworkCore` to `AuditLogService.cs` for `AsNoTracking`, `CountAsync`, `ToListAsync`
- [ ] Create `AdminAuditLogController.cs` with `[Authorize(Roles = "Admin")]` and GET endpoint
- [ ] Add `using PropelIQ.Api.Modules.Audit.Models` to controller for response types
- [ ] Run `dotnet build` — verify zero errors
- [ ] Smoke test endpoint returns 200 with paginated data
