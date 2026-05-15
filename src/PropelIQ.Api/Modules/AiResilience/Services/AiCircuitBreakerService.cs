using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.AiResilience.Configuration;
using PropelIQ.Api.Modules.AiResilience.Entities;
using PropelIQ.Api.Modules.AiResilience.Models;
using Serilog;

namespace PropelIQ.Api.Modules.AiResilience.Services;

/// <summary>
/// Circuit breaker state machine for the AI clinical pipeline.
/// Implements Closed → Open → HalfOpen → Closed transitions.
/// Persists state to PostgreSQL so behavior survives restarts.
/// </summary>
public interface IAiCircuitBreakerService
{
    /// <summary>
    /// Get current circuit breaker state and alert status.
    /// </summary>
    Task<AiCircuitStateDto> GetCurrentStateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Record an AI pipeline failure. Opens circuit when configured failure threshold is reached.
    /// </summary>
    Task RecordFailureAsync(string failureReason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Record successful processing. Resets failure streak if circuit is Closed.
    /// </summary>
    Task RecordSuccessAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if circuit is Open. Used by document processing workers to gate execution.
    /// </summary>
    Task<bool> IsCircuitOpenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if circuit is HalfOpen and eligible for probe execution.
    /// </summary>
    Task<bool> IsHalfOpenEligibleAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Manually reset circuit to Closed state (operational intervention).
    /// </summary>
    Task ResetAsync(string? userId, string? reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Acknowledge operational alert (marks as acknowledged but does NOT reset circuit).
    /// </summary>
    Task AcknowledgeAlertAsync(string? userId, string? reason, CancellationToken cancellationToken = default);
}

/// <summary>
/// Default implementation of circuit breaker state machine.
/// </summary>
public sealed class AiCircuitBreakerService : IAiCircuitBreakerService
{
    private const string MissingTableSqlState = "42P01";
    private const string HealthStateTableName = "ai_pipeline_health_states";

    private readonly PropelIQDbContext _dbContext;
    private readonly ILogger<AiCircuitBreakerService> _logger;
    private readonly AiCircuitBreakerOptions _options;

    public AiCircuitBreakerService(
        PropelIQDbContext dbContext,
        ILogger<AiCircuitBreakerService> logger,
        IOptions<AiCircuitBreakerOptions> options)
    {
        _dbContext = dbContext;
        _logger = logger;
        _options = options.Value;
    }

    public async Task<AiCircuitStateDto> GetCurrentStateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var state = await GetOrCreateStateAsync(cancellationToken);
            return MapToDto(state);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit breaker table '{Table}' is missing. Returning fail-open CLOSED state.",
                HealthStateTableName);

            return MapToDto(CreateTransientClosedState());
        }
    }

    public async Task RecordFailureAsync(string failureReason, CancellationToken cancellationToken = default)
    {
        AiPipelineHealthState state;

        try
        {
            state = await GetOrCreateStateAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "Skipping AI circuit failure persistence because table '{Table}' is missing.",
                HealthStateTableName);
            return;
        }

        var threshold = Math.Max(1, _options.FailureThreshold);
        var windowMinutes = Math.Max(1, _options.FailureWindowMinutes);

        // Reset failure count if rolling window has expired.
        if (state.LastFailureAtUtc.HasValue &&
            DateTime.UtcNow.Subtract(state.LastFailureAtUtc.Value).TotalMinutes > windowMinutes)
        {
            state.ConsecutiveFailureCount = 0;
        }

        state.ConsecutiveFailureCount++;
        state.LastFailureAtUtc = DateTime.UtcNow;
        state.LastTransitionAtUtc = DateTime.UtcNow;

        _logger.LogWarning(
            "AI pipeline failure recorded. Count={FailureCount}, Reason={Reason}",
            state.ConsecutiveFailureCount,
            failureReason);

        // Open on threshold in Closed state or immediately reopen from HalfOpen on a failed probe.
        var wasHalfOpen = state.State == "HalfOpen";
        var shouldOpen = (state.State == "Closed" && state.ConsecutiveFailureCount >= threshold)
            || wasHalfOpen;
        if (shouldOpen)
        {
            state.State = "Open";
            state.OpenedAtUtc = DateTime.UtcNow;
            state.TransitionReason = wasHalfOpen
                ? "Reopened after half-open probe failure"
                : $"Opened after {state.ConsecutiveFailureCount} consecutive failures within {windowMinutes} minutes";
            state.IsAlertActive = true;
            state.AlertCreatedAtUtc = DateTime.UtcNow;

            _logger.LogError(
                "AI circuit breaker OPENED. FailureCount={FailureCount}, Threshold={Threshold}, Reason={Reason}",
                state.ConsecutiveFailureCount,
                threshold,
                state.TransitionReason);
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit failure state not saved because table '{Table}' is missing.",
                HealthStateTableName);
        }
    }

    public async Task RecordSuccessAsync(CancellationToken cancellationToken = default)
    {
        AiPipelineHealthState state;

        try
        {
            state = await GetOrCreateStateAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "Skipping AI circuit success persistence because table '{Table}' is missing.",
                HealthStateTableName);
            return;
        }

        if (state.State == "Closed")
        {
            // Reset failure count on success in Closed state
            state.ConsecutiveFailureCount = 0;
            state.LastFailureAtUtc = null;
            _logger.LogInformation("AI pipeline success recorded. Failure counter reset.");
        }
        else if (state.State == "HalfOpen")
        {
            // Successful probe in half-open closes circuit and resumes processing
            state.State = "Closed";
            state.ConsecutiveFailureCount = 0;
            state.LastFailureAtUtc = null;
            state.OpenedAtUtc = null;
            state.TransitionReason = "Closed after successful half-open probe";
            state.LastTransitionAtUtc = DateTime.UtcNow;
            // Keep alert active until manually acknowledged
            _logger.LogInformation("AI circuit breaker CLOSED after successful half-open probe. Processing resumes.");
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit success state not saved because table '{Table}' is missing.",
                HealthStateTableName);
        }
    }

    public async Task<bool> IsCircuitOpenAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var state = await GetOrCreateStateAsync(cancellationToken);
            return state.State == "Open";
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit breaker table '{Table}' is missing. Failing open (treating as CLOSED).",
                HealthStateTableName);
            return false;
        }
    }

    public async Task<bool> IsHalfOpenEligibleAsync(CancellationToken cancellationToken = default)
    {
        AiPipelineHealthState state;

        try
        {
            state = await GetOrCreateStateAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit breaker table '{Table}' is missing. Half-open probe is not applicable.",
                HealthStateTableName);
            return false;
        }

        if (state.State != "Open" || !state.OpenedAtUtc.HasValue)
        {
            return false;
        }

        var cooldownMinutes = Math.Max(1, _options.CooldownMinutes);

        // Half-open eligible after configured cooldown.
        var timeInOpen = DateTime.UtcNow.Subtract(state.OpenedAtUtc.Value);
        if (timeInOpen.TotalMinutes >= cooldownMinutes)
        {
            // Transition to half-open
            state.State = "HalfOpen";
            state.TransitionReason = $"Transitioned to HalfOpen for health probe after {cooldownMinutes} minutes";
            state.LastTransitionAtUtc = DateTime.UtcNow;
            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) when (IsMissingHealthStateTable(ex))
            {
                _logger.LogWarning(
                    ex,
                    "Could not persist HALF-OPEN transition because table '{Table}' is missing.",
                    HealthStateTableName);
                return false;
            }

            _logger.LogInformation("AI circuit breaker transitioned to HALF-OPEN. Health probe eligible.");
            return true;
        }

        return false;
    }

    public async Task ResetAsync(string? userId, string? reason, CancellationToken cancellationToken = default)
    {
        AiPipelineHealthState state;

        try
        {
            state = await GetOrCreateStateAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "Skipping AI circuit reset persistence because table '{Table}' is missing.",
                HealthStateTableName);
            return;
        }

        state.State = "Closed";
        state.ConsecutiveFailureCount = 0;
        state.LastFailureAtUtc = null;
        state.OpenedAtUtc = null;
        state.TransitionReason = "Manually reset to Closed";
        state.LastTransitionAtUtc = DateTime.UtcNow;
        state.AcknowledgedByUserId = userId;
        state.AcknowledgedAtUtc = DateTime.UtcNow;
        state.AcknowledgmentReason = reason ?? "Manual reset";
        state.IsAlertActive = false;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit reset state not saved because table '{Table}' is missing.",
                HealthStateTableName);
            return;
        }

        _logger.LogInformation(
            "AI circuit breaker manually RESET to Closed by {UserId}. Reason={Reason}",
            userId ?? "unknown",
            reason ?? "no reason provided");
    }

    public async Task AcknowledgeAlertAsync(string? userId, string? reason, CancellationToken cancellationToken = default)
    {
        AiPipelineHealthState state;

        try
        {
            state = await GetOrCreateStateAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "Skipping AI circuit alert acknowledgment because table '{Table}' is missing.",
                HealthStateTableName);
            return;
        }

        state.AcknowledgedByUserId = userId;
        state.AcknowledgedAtUtc = DateTime.UtcNow;
        state.AcknowledgmentReason = reason ?? "Alert acknowledged";
        state.IsAlertActive = false;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (IsMissingHealthStateTable(ex))
        {
            _logger.LogWarning(
                ex,
                "AI circuit acknowledgment not saved because table '{Table}' is missing.",
                HealthStateTableName);
            return;
        }

        _logger.LogInformation(
            "AI circuit breaker alert acknowledged by {UserId}. Reason={Reason}",
            userId ?? "unknown",
            reason ?? "no reason provided");
    }

    private async Task<AiPipelineHealthState> GetOrCreateStateAsync(CancellationToken cancellationToken)
    {
        var state = await _dbContext.Set<AiPipelineHealthState>()
            .FirstOrDefaultAsync(cancellationToken);

        if (state != null)
        {
            return state;
        }

        // Create initial state on first access
        state = new AiPipelineHealthState
        {
            Id = Guid.NewGuid(),
            State = "Closed",
            ConsecutiveFailureCount = 0,
            LastFailureAtUtc = null,
            OpenedAtUtc = null,
            LastTransitionAtUtc = DateTime.UtcNow,
            TransitionReason = "Initial state",
            IsAlertActive = false,
            AlertCreatedAtUtc = null,
            AcknowledgedByUserId = null,
            AcknowledgedAtUtc = null,
            AcknowledgmentReason = null
        };

        _dbContext.Set<AiPipelineHealthState>().Add(state);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return state;
    }

    private AiCircuitStateDto MapToDto(AiPipelineHealthState state)
    {
        int? minutesUntilHalfOpen = null;
        if (state.State == "Open" && state.OpenedAtUtc.HasValue)
        {
            var cooldownMinutes = Math.Max(1, _options.CooldownMinutes);
            var timeInOpen = DateTime.UtcNow.Subtract(state.OpenedAtUtc.Value);
            var remaining = cooldownMinutes - (int)timeInOpen.TotalMinutes;
            minutesUntilHalfOpen = Math.Max(0, remaining);
        }

        return new AiCircuitStateDto(
            Id: state.Id,
            State: state.State,
            ConsecutiveFailureCount: state.ConsecutiveFailureCount,
            LastFailureAtUtc: state.LastFailureAtUtc,
            OpenedAtUtc: state.OpenedAtUtc,
            LastTransitionAtUtc: state.LastTransitionAtUtc,
            TransitionReason: state.TransitionReason,
            IsAlertActive: state.IsAlertActive,
            AlertCreatedAtUtc: state.AlertCreatedAtUtc,
            AcknowledgedByUserId: state.AcknowledgedByUserId,
            AcknowledgedAtUtc: state.AcknowledgedAtUtc,
            AcknowledgmentReason: state.AcknowledgmentReason,
            MinutesUntilHalfOpenEligible: minutesUntilHalfOpen
        );
    }

    private static AiPipelineHealthState CreateTransientClosedState()
    {
        return new AiPipelineHealthState
        {
            Id = Guid.Empty,
            State = "Closed",
            ConsecutiveFailureCount = 0,
            LastFailureAtUtc = null,
            OpenedAtUtc = null,
            LastTransitionAtUtc = DateTime.UtcNow,
            TransitionReason = "Transient fail-open state (missing table)",
            IsAlertActive = false,
            AlertCreatedAtUtc = null,
            AcknowledgedByUserId = null,
            AcknowledgedAtUtc = null,
            AcknowledgmentReason = null,
        };
    }

    private static bool IsMissingHealthStateTable(Exception ex)
    {
        if (ex is PostgresException postgresEx)
        {
            return postgresEx.SqlState == MissingTableSqlState
                && postgresEx.MessageText.Contains(HealthStateTableName, StringComparison.OrdinalIgnoreCase);
        }

        if (ex is DbUpdateException dbUpdateException && dbUpdateException.InnerException is not null)
        {
            return IsMissingHealthStateTable(dbUpdateException.InnerException);
        }

        return ex.InnerException is not null && IsMissingHealthStateTable(ex.InnerException);
    }
}
