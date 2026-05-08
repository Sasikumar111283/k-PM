using PropelIQ.Api.Modules.Notifications.Adapters;

namespace PropelIQ.Api.Modules.Notifications.Policies;

/// <summary>
/// Shared exponential backoff retry decorator for notification adapters (AC-4, NFR-014).
/// Executes up to 3 attempts with delays of 1s then 2s between attempts.
/// Logs each failed attempt at DEBUG; emits WARN after all retries exhausted.
/// </summary>
public class NotificationRetryPolicy
{
    private static readonly TimeSpan[] Backoffs =
    [
        TimeSpan.FromSeconds(1),  // Delay before attempt 2
        TimeSpan.FromSeconds(2),  // Delay before attempt 3
    ];

    public async Task<NotificationResult> ExecuteAsync(
        Func<int, Task<NotificationResult>> operation,
        Action<int, TimeSpan, Exception> onRetry,
        Func<Exception, NotificationResult> onExhausted,
        CancellationToken cancellationToken = default)
    {
        Exception? lastException = null;

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                return await operation(attempt);
            }
            catch (Exception ex)
            {
                lastException = ex;
                if (attempt < 3)
                {
                    var delay = Backoffs[attempt - 1];
                    onRetry(attempt, delay, ex);
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }

        return onExhausted(lastException!);
    }
}
