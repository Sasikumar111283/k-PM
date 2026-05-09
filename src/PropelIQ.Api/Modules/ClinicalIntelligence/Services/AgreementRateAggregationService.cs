using System.Text.Json;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Queries;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public interface IAgreementRateAggregationService
{
    /// <summary>
    /// Returns the full admin agreement-rate dashboard (SCR-023).
    /// Covers overall rate, per-provider breakdown, per-patient session summaries,
    /// action counts, and recently rejected codes.
    /// Writes an audit View event for every access (AC-4 / us_045).
    /// </summary>
    Task<AgreementRateDashboardResponse> GetDashboardAsync(
        GetAgreementRateDashboardQuery query,
        string actorUserId,
        string actorRole,
        string sourceIp,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Orchestrates the agreement-rate admin dashboard projection (SCR-023 / us_045).
///
/// Delegates DB projection to <see cref="GetAgreementRateDashboardQueryHandler"/>.
/// Writes an immutable AuditLog View event after each dashboard access (AC-4).
/// </summary>
public sealed class AgreementRateAggregationService : IAgreementRateAggregationService
{
    private readonly GetAgreementRateDashboardQueryHandler _queryHandler;
    private readonly IAuditService _auditService;
    private readonly ILogger<AgreementRateAggregationService> _logger;

    public AgreementRateAggregationService(
        GetAgreementRateDashboardQueryHandler queryHandler,
        IAuditService auditService,
        ILogger<AgreementRateAggregationService> logger)
    {
        _queryHandler = queryHandler;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AgreementRateDashboardResponse> GetDashboardAsync(
        GetAgreementRateDashboardQuery query,
        string actorUserId,
        string actorRole,
        string sourceIp,
        CancellationToken cancellationToken = default)
    {
        var result = await _queryHandler.ExecuteAsync(query, cancellationToken);

        // Immutable audit trail — every dashboard access is logged (AC-4 / us_045).
        var additionalContext = JsonSerializer.Serialize(new
        {
            overallRate       = result.OverallAgreementRatePercent,
            thresholdStatus   = result.ThresholdStatus.ToString(),
            totalSessionCount = result.TotalSessionCount,
            fromUtc           = query.FromUtc?.ToString("O"),
            toUtc             = query.ToUtc?.ToString("O"),
        });

        await _auditService.LogAsync(new AuditLogRequest(
            ActorUserId: actorUserId,
            ActorRole: actorRole,
            Action: AuditAction.View,
            EntityType: "AgreementRateDashboard",
            EntityId: "global",
            SourceIPAddress: sourceIp,
            AdditionalContext: additionalContext));

        _logger.LogInformation(
            "Agreement rate dashboard served to actor {ActorUserId}. Rate={Rate} Threshold={Threshold}",
            actorUserId, result.OverallAgreementRatePercent, result.ThresholdStatus);

        return result;
    }
}
