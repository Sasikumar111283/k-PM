namespace PropelIQ.Api.Infrastructure.Jobs;

/// <summary>
/// No-op startup validation job.
/// Enqueued on first-run startup to confirm Hangfire dequeues and executes jobs from PostgreSQL (AC-2).
/// Has no side effects — safe to run repeatedly.
/// </summary>
public class PingJob
{
    private readonly ILogger<PingJob> _logger;

    public PingJob(ILogger<PingJob> logger) => _logger = logger;

    public void Execute()
    {
        _logger.LogInformation("Hangfire ping job executed. Background job processor is operational.");
    }
}
