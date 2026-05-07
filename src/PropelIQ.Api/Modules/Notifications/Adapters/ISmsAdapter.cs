namespace PropelIQ.Api.Modules.Notifications.Adapters;

public interface ISmsAdapter
{
    Task<NotificationResult> SendAsync(
        string toPhoneNumber,
        string message,
        CancellationToken cancellationToken = default);
}
