using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Queries;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Controllers;

/// <summary>
/// Admin-only agreement-rate reporting endpoints (SCR-023 / us_045).
///
/// Exposes the global agreement-rate dashboard for clinical quality governance.
/// Restricted to Admin role — staff code-verification uses the patient-scoped
/// <see cref="ClinicalCodeSuggestionController"/> endpoints instead.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/v1/admin/agreement-rate")]
public sealed class AgreementRateAdminController : ControllerBase
{
    private readonly IAgreementRateAggregationService _aggregationService;

    public AgreementRateAdminController(IAgreementRateAggregationService aggregationService)
    {
        _aggregationService = aggregationService;
    }

    private string? CurrentUserId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Admin";

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>
    /// SCR-023 — Admin agreement-rate dashboard.
    ///
    /// Returns the overall AI-Human agreement rate across all sessions, a per-provider
    /// breakdown, per-patient session summaries, action counts, and recently rejected codes.
    ///
    /// Threshold classification:
    ///   MeetsTarget     ≥ 98%  — clinical quality target met
    ///   BelowTargetAmber  94–97% — approaching threshold, amber warning
    ///   BelowTargetRed  &lt; 94%  — critical quality regression
    ///
    /// Query parameters are all optional; omitting them returns a global snapshot.
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType<AgreementRateDashboardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] int recentRejectionLimit = 25,
        [FromQuery] int sessionLimit = 100,
        [FromQuery] string? staffUserId = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (recentRejectionLimit is < 1 or > 200)
        {
            return BadRequest(new { code = "INVALID_LIMIT", message = "recentRejectionLimit must be between 1 and 200." });
        }

        if (sessionLimit is < 1 or > 500)
        {
            return BadRequest(new { code = "INVALID_LIMIT", message = "sessionLimit must be between 1 and 500." });
        }

        if (fromUtc.HasValue && toUtc.HasValue && fromUtc.Value > toUtc.Value)
        {
            return BadRequest(new { code = "INVALID_DATE_RANGE", message = "fromUtc must be before or equal to toUtc." });
        }

        var query = new GetAgreementRateDashboardQuery(
            RecentRejectionLimit: recentRejectionLimit,
            SessionLimit: sessionLimit,
            StaffUserIdFilter: staffUserId,
            FromUtc: fromUtc,
            ToUtc: toUtc);

        var result = await _aggregationService.GetDashboardAsync(
            query,
            actorUserId: CurrentUserId!,
            actorRole: CurrentRole,
            sourceIp: ClientIp ?? "unknown",
            cancellationToken: cancellationToken);

        return Ok(result);
    }
}
