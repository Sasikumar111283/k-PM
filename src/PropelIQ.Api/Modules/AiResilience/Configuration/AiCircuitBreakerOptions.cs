namespace PropelIQ.Api.Modules.AiResilience.Configuration;

/// <summary>
/// Configuration options for AI circuit breaker failure threshold behavior.
/// </summary>
public sealed class AiCircuitBreakerOptions
{
    public const string SectionName = "AiResilience:CircuitBreaker";

    /// <summary>
    /// Number of consecutive failures in the failure window required to open the breaker.
    /// </summary>
    public int FailureThreshold { get; set; } = 3;

    /// <summary>
    /// Rolling failure window in minutes used to reset stale failure streaks.
    /// </summary>
    public int FailureWindowMinutes { get; set; } = 5;

    /// <summary>
    /// Cooldown in minutes that breaker remains open before half-open probe is allowed.
    /// </summary>
    public int CooldownMinutes { get; set; } = 10;
}
