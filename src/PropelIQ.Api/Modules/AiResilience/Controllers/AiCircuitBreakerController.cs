using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.AiResilience.Models;
using PropelIQ.Api.Modules.AiResilience.Services;
using System.Security.Claims;

namespace PropelIQ.Api.Modules.AiResilience.Controllers;

/// <summary>
/// Circuit breaker state management endpoints for operational staff.
/// Requires Staff or Admin role.
/// </summary>
[ApiController]
[Route("api/v1/staff")]
[Authorize(Roles = "Staff,Admin")]
public sealed class AiCircuitBreakerController : ControllerBase
{
    private readonly IAiCircuitBreakerService _circuitBreakerService;
    private readonly IAiPipelineHealthProbeService _healthProbeService;
    private readonly ILogger<AiCircuitBreakerController> _logger;

    public AiCircuitBreakerController(
        IAiCircuitBreakerService circuitBreakerService,
        IAiPipelineHealthProbeService healthProbeService,
        ILogger<AiCircuitBreakerController> logger)
    {
        _circuitBreakerService = circuitBreakerService;
        _healthProbeService = healthProbeService;
        _logger = logger;
    }

    /// <summary>
    /// Get current AI circuit breaker state and operational alert status.
    /// </summary>
    [HttpGet("ai/circuit-breaker/state")]
    public async Task<IActionResult> GetCircuitState(CancellationToken cancellationToken)
    {
        var state = await _circuitBreakerService.GetCurrentStateAsync(cancellationToken);
        return Ok(state);
    }

    /// <summary>
    /// Manually reset AI circuit breaker to Closed state.
    /// Operational intervention endpoint — logs audit trail.
    /// </summary>
    [HttpPost("ai/circuit-breaker/reset")]
    public async Task<IActionResult> ResetCircuitBreaker(
        [FromBody] AiCircuitResetRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        await _circuitBreakerService.ResetAsync(userId, request.Reason, cancellationToken);

        _logger.LogInformation(
            "AI circuit breaker reset by {UserId}. Reason: {Reason}",
            userId ?? "unknown",
            request.Reason);

        var updatedState = await _circuitBreakerService.GetCurrentStateAsync(cancellationToken);
        return Ok(updatedState);
    }

    /// <summary>
    /// Acknowledge operational alert for AI circuit breaker.
    /// Does NOT reset the circuit — only marks alert as acknowledged.
    /// </summary>
    [HttpPost("ai/circuit-breaker/acknowledge-alert")]
    public async Task<IActionResult> AcknowledgeAlert(
        [FromBody] AiCircuitAcknowledgeRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        await _circuitBreakerService.AcknowledgeAlertAsync(userId, request.Reason, cancellationToken);

        _logger.LogInformation(
            "AI circuit breaker alert acknowledged by {UserId}. Reason: {Reason}",
            userId ?? "unknown",
            request.Reason);

        var updatedState = await _circuitBreakerService.GetCurrentStateAsync(cancellationToken);
        return Ok(updatedState);
    }

    /// <summary>
    /// Execute health probe during half-open state (internal probe trigger).
    /// Normally triggered automatically; exposed here for testing/manual intervention.
    /// </summary>
    [HttpPost("ai/circuit-breaker/health-probe")]
    [Authorize(Policy = "InternalEndpoint")]
    public async Task<IActionResult> ExecuteHealthProbe(CancellationToken cancellationToken)
    {
        var isHalfOpenEligible = await _circuitBreakerService.IsHalfOpenEligibleAsync(cancellationToken);

        if (!isHalfOpenEligible)
        {
            return BadRequest(new { error = "Circuit is not in half-open state or not eligible for probe yet" });
        }

        var probeSucceeded = await _healthProbeService.ExecuteHealthProbeAsync(cancellationToken);

        if (probeSucceeded)
        {
            await _circuitBreakerService.RecordSuccessAsync(cancellationToken);
            var closedState = await _circuitBreakerService.GetCurrentStateAsync(cancellationToken);
            return Ok(new { status = "closed", state = closedState });
        }
        else
        {
            await _circuitBreakerService.RecordFailureAsync("Health probe failed", cancellationToken);
            var reopenedState = await _circuitBreakerService.GetCurrentStateAsync(cancellationToken);
            return Ok(new { status = "reopened", state = reopenedState });
        }
    }
}
