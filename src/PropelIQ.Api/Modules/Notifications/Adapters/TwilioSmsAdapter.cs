using Twilio;
using Twilio.Rest.Api.V2010.Account;
using PropelIQ.Api.Modules.Notifications.Policies;

namespace PropelIQ.Api.Modules.Notifications.Adapters;

/// <summary>
/// Twilio .NET SDK 7.x implementation of ISmsAdapter (AC-2).
/// Provider selection is config-driven: set Notifications:SmsProvider = "Twilio" in appsettings.
/// Wraps all sends in NotificationRetryPolicy (AC-4).
/// </summary>
public class TwilioSmsAdapter : ISmsAdapter
{
    private readonly IConfiguration _config;
    private readonly NotificationRetryPolicy _retry;
    private readonly ILogger<TwilioSmsAdapter> _logger;

    public TwilioSmsAdapter(
        IConfiguration config,
        NotificationRetryPolicy retry,
        ILogger<TwilioSmsAdapter> logger)
    {
        _config = config;
        _retry = retry;
        _logger = logger;

        TwilioClient.Init(
            _config["Notifications:Twilio:AccountSid"],
            _config["Notifications:Twilio:AuthToken"]);
    }

    public async Task<NotificationResult> SendAsync(
        string toPhoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        return await _retry.ExecuteAsync(
            async (attempt) =>
            {
                var msg = await MessageResource.CreateAsync(
                    body: message,
                    from: new Twilio.Types.PhoneNumber(_config["Notifications:Twilio:FromNumber"]),
                    to: new Twilio.Types.PhoneNumber(toPhoneNumber));

                var result = new NotificationResult(true, "SMS", toPhoneNumber, "Sent", attempt);
                _logger.LogInformation("Notification dispatched. {@Result}", result);
                return result;
            },
            onRetry: (attempt, delay, ex) =>
                _logger.LogDebug(ex,
                    "SMS send attempt {Attempt} failed. Retrying in {DelayMs}ms.",
                    attempt, delay.TotalMilliseconds),
            onExhausted: (ex) =>
            {
                var result = new NotificationResult(false, "SMS", toPhoneNumber, "Failed", 3, ex.Message);
                _logger.LogWarning(ex, "SMS delivery exhausted retries. {@Result}", result);
                return result;
            });
    }
}
