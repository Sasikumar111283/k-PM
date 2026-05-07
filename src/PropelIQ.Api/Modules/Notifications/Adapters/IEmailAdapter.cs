namespace PropelIQ.Api.Modules.Notifications.Adapters;

public interface IEmailAdapter
{
    bool IsEnabled { get; }

    Task<NotificationResult> SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Structured result returned by every notification send operation.
/// Properties map directly to the required AC-1 log fields:
/// channel, recipient, status, attemptCount.
/// </summary>
public record NotificationResult(
    bool Success,
    string Channel,
    string Recipient,
    string Status,       // "Sent", "Failed", "Disabled"
    int AttemptCount,
    string? Error = null);
