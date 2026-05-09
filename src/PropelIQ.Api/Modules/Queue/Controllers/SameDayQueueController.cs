using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Queue.Contracts;
using PropelIQ.Api.Modules.Queue.Queries;
using PropelIQ.Api.Modules.Queue.Services;

namespace PropelIQ.Api.Modules.Queue.Controllers;

[ApiController]
[Authorize(Roles = "Staff")]
[Route("api/v1/queue/same-day")]
public sealed class SameDayQueueController : ControllerBase
{
    private readonly IGetSameDayQueueQuery _getSameDayQueueQuery;
    private readonly IQueueReorderingService _queueReorderingService;
    private readonly IQueueRemovalService _queueRemovalService;

    public SameDayQueueController(
        IGetSameDayQueueQuery getSameDayQueueQuery,
        IQueueReorderingService queueReorderingService,
        IQueueRemovalService queueRemovalService)
    {
        _getSameDayQueueQuery = getSameDayQueueQuery;
        _queueReorderingService = queueReorderingService;
        _queueRemovalService = queueRemovalService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SameDayQueueItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] DateOnly? queueDate, CancellationToken cancellationToken)
    {
        var targetDate = queueDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var queue = await _getSameDayQueueQuery.ExecuteAsync(targetDate, cancellationToken);
        return Ok(queue);
    }

    [HttpPatch("{queueEntryId:guid}/position")]
    [ProducesResponseType<QueueReorderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<QueueReorderResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reorder(
        Guid queueEntryId,
        [FromBody] ReorderQueueItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "QUEUE_REORDER_VALIDATION_FAILED",
                message = "Please provide a valid queue reorder request.",
                errors = ModelState,
            });
        }

        var actorUserId = CurrentStaffUserId();
        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            return Unauthorized();
        }

        var result = await _queueReorderingService.ReorderAsync(
            actorUserId,
            CurrentRole(),
            SourceIpAddress(),
            queueEntryId,
            request,
            cancellationToken);

        if (!result.Success && string.Equals(result.Code, "QUEUE_ENTRY_NOT_FOUND", StringComparison.Ordinal))
        {
            return NotFound(result);
        }

        if (!result.Success)
        {
            return UnprocessableEntity(result);
        }

        return Ok(result);
    }

    [HttpPost("{queueEntryId:guid}/remove")]
    [ProducesResponseType<QueueRemovalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<QueueRemovalResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Remove(
        Guid queueEntryId,
        [FromBody] RemoveQueueItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "QUEUE_REMOVE_VALIDATION_FAILED",
                message = "Please provide valid removal confirmation details.",
                errors = ModelState,
            });
        }

        var actorUserId = CurrentStaffUserId();
        if (string.IsNullOrWhiteSpace(actorUserId))
        {
            return Unauthorized();
        }

        var result = await _queueRemovalService.RemoveAsync(
            actorUserId,
            CurrentRole(),
            SourceIpAddress(),
            queueEntryId,
            request,
            cancellationToken);

        if (!result.Success && string.Equals(result.Code, "QUEUE_ENTRY_NOT_FOUND", StringComparison.Ordinal))
        {
            return NotFound(result);
        }

        if (!result.Success)
        {
            return UnprocessableEntity(result);
        }

        return Ok(result);
    }

    private string? CurrentStaffUserId()
    {
        return User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private string CurrentRole()
    {
        return User.FindFirstValue(ClaimTypes.Role) ?? "Staff";
    }

    private string SourceIpAddress()
    {
        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
