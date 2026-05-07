using PropelIQ.Api.Modules.Notifications.Policies;

namespace PropelIQ.Api.Modules.Notifications.Adapters;

/// <summary>
/// TextBelt REST API implementation of ISmsAdapter using IHttpClientFactory (AC-2).
/// No external SDK dependency — uses standard HttpClient POST to https://textbelt.com/text.
/// Provider selection is config-driven: set Notifications:SmsProvider = "TextBelt" in appsettings.
/// The free TextBelt API key ("textbelt") sends 1 message/day; replace with a paid key for production.
/// Wraps all sends in NotificationRetryPolicy (AC-4).
/// </summary>
public class TextBeltSmsAdapter : ISmsAdapter
{
    private static readonly Uri TextBeltEndpoint = new("https://textbelt.com/text");

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly NotificationRetryPolicy _retry;
    private readonly ILogger<TextBeltSmsAdapter> _logger;

    public TextBeltSmsAdapter(
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        NotificationRetryPolicy retry,
        ILogger<TextBeltSmsAdapter> logger)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
        _retry = retry;
        _logger = logger;
    }

    public async Task<NotificationResult> SendAsync(
        string toPhoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        return await _retry.ExecuteAsync(
            async (attempt) =>
            {
                var client = _httpClientFactory.CreateClient();
                var payload = new FormUrlEncodedContent(
                [
                    new KeyValuePair<string, string>("phone", toPhoneNumber),
                    new KeyValuePair<string, string>("message", message),
                    new KeyValuePair<string, string>("key", _config["Notifications:TextBelt:ApiKey"] ?? "textbelt")
                ]);

                var response = await client.PostAsync(TextBeltEndpoint, payload, cancellationToken);
                response.EnsureSuccessStatusCode();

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
