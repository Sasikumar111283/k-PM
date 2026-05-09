using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Controllers;

[ApiController]
[Route("api/v1/staff")]
[Authorize(Roles = "Staff,Admin")]
public sealed class ClinicalConflictController : ControllerBase
{
    private readonly IClinicalConflictDetectionService _conflictDetectionService;
    private readonly ILogger<ClinicalConflictController> _logger;

    public ClinicalConflictController(
        IClinicalConflictDetectionService conflictDetectionService,
        ILogger<ClinicalConflictController> logger)
    {
        _conflictDetectionService = conflictDetectionService;
        _logger = logger;
    }

    [HttpGet("patients/{patientId}/conflicts")]
    public async Task<IActionResult> GetByPatientId(
        [FromRoute] string patientId,
        CancellationToken cancellationToken)
    {
        var conflicts = await _conflictDetectionService.GetByPatientAsync(patientId, cancellationToken);
        return Ok(conflicts);
    }

    [HttpPost("conflicts/{conflictId:guid}/acknowledge")]
    public async Task<IActionResult> Acknowledge(
        [FromRoute] Guid conflictId,
        CancellationToken cancellationToken)
    {
        var acknowledgedByUserId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(acknowledgedByUserId))
        {
            return Unauthorized();
        }

        var acknowledged = await _conflictDetectionService.AcknowledgeAsync(
            conflictId,
            acknowledgedByUserId,
            cancellationToken);

        if (acknowledged is null)
        {
            return NotFound();
        }

        _logger.LogInformation(
            "Clinical conflict acknowledged. ConflictId={ConflictId}, AcknowledgedBy={AcknowledgedBy}",
            conflictId,
            acknowledgedByUserId);

        return Ok(acknowledged);
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
    }
}