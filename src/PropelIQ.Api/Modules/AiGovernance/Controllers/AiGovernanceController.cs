using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.AiGovernance.Models;
using PropelIQ.Api.Modules.AiGovernance.Services;

namespace PropelIQ.Api.Modules.AiGovernance.Controllers;

[ApiController]
[Route("api/v1/staff/ai-governance")]
[Authorize(Roles = "Staff,Admin")]
public sealed class AiGovernanceController : ControllerBase
{
    private readonly IModelVersionPinningService _modelVersionPinningService;
    private readonly IAgreementRateMonitorService _agreementRateMonitorService;

    public AiGovernanceController(
        IModelVersionPinningService modelVersionPinningService,
        IAgreementRateMonitorService agreementRateMonitorService)
    {
        _modelVersionPinningService = modelVersionPinningService;
        _agreementRateMonitorService = agreementRateMonitorService;
    }

    [HttpGet("model-version")]
    public async Task<IActionResult> GetModelVersionStatus(CancellationToken cancellationToken)
    {
        var manifest = await _modelVersionPinningService.GetCurrentManifestAsync(cancellationToken);
        return Ok(manifest);
    }

    [HttpPost("model-version/validate")]
    public async Task<IActionResult> ValidatePinnedVersion(CancellationToken cancellationToken)
    {
        var manifest = await _modelVersionPinningService.ValidateAndPersistAsync(cancellationToken);
        return Ok(manifest);
    }

    [HttpGet("rollback-readiness")]
    public async Task<IActionResult> GetRollbackReadiness(CancellationToken cancellationToken)
    {
        var readiness = await _modelVersionPinningService.GetRollbackReadinessAsync(cancellationToken);
        return Ok(readiness);
    }

    [HttpGet("agreement-monitor")]
    public async Task<IActionResult> GetAgreementMonitorState(CancellationToken cancellationToken)
    {
        var state = await _agreementRateMonitorService.GetCurrentStateAsync(cancellationToken);
        return Ok(state);
    }

    [HttpPost("agreement-snapshots")]
    public async Task<IActionResult> PublishAgreementSnapshot(
        [FromBody] AgreementRateSnapshotDto snapshot,
        CancellationToken cancellationToken)
    {
        await _agreementRateMonitorService.PushSnapshotAsync(snapshot, cancellationToken);
        var state = await _agreementRateMonitorService.EvaluateLatestAsync(cancellationToken);
        return Ok(state);
    }
}
