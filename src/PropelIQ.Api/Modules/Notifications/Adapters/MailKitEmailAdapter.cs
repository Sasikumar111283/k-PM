using MailKit.Net.Smtp;
using MimeKit;
using PropelIQ.Api.Modules.Notifications.Policies;
using PropelIQ.Api.Modules.Notifications.Validators;

namespace PropelIQ.Api.Modules.Notifications.Adapters;

/// <summary>
/// MailKit 4.x SMTP implementation of IEmailAdapter (TR-011).
/// Validates SMTP config at construction time; sets IsEnabled = false on misconfiguration
/// so booking flows are not blocked (edge case requirement).
/// Wraps all sends in NotificationRetryPolicy (AC-4).
/// </summary>
public class MailKitEmailAdapter : IEmailAdapter
{
    public bool IsEnabled { get; private set; }

    private readonly IConfiguration _config;
    private readonly NotificationRetryPolicy _retry;
    private readonly ILogger<MailKitEmailAdapter> _logger;

    public MailKitEmailAdapter(
        IConfiguration config,
        NotificationRetryPolicy retry,
        ILogger<MailKitEmailAdapter> logger)
    {
        _config = config;
        _retry = retry;
        _logger = logger;
        IsEnabled = SmtpConfigValidator.Validate(config, logger);
    }

    public async Task<NotificationResult> SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<EmailAttachment>? attachments = null)
    {
        if (!IsEnabled)
            return new NotificationResult(false, "Email", recipient, "Disabled", 0);

        return await _retry.ExecuteAsync(
            async (attempt) =>
            {
                using var client = new SmtpClient();

                await client.ConnectAsync(
                    _config["Notifications:Smtp:Host"]!,
                    _config.GetValue<int>("Notifications:Smtp:Port", 587),
                    MailKit.Security.SecureSocketOptions.StartTls,
                    cancellationToken);

                await client.AuthenticateAsync(
                    _config["Notifications:Smtp:Username"]!,
                    _config["Notifications:Smtp:Password"]!,
                    cancellationToken);

                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(_config["Notifications:Smtp:FromAddress"]!));
                message.To.Add(MailboxAddress.Parse(recipient));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = htmlBody,
                };

                if (attachments is not null)
                {
                    foreach (var attachment in attachments)
                    {
                        bodyBuilder.Attachments.Add(
                            attachment.FileName,
                            attachment.Content,
                            ContentType.Parse(attachment.ContentType));
                    }
                }

                message.Body = bodyBuilder.ToMessageBody();

                await client.SendAsync(message, cancellationToken);
                await client.DisconnectAsync(true, cancellationToken);

                var result = new NotificationResult(true, "Email", recipient, "Sent", attempt);
                _logger.LogInformation("Notification dispatched. {@Result}", result);
                return result;
            },
            onRetry: (attempt, delay, ex) =>
                _logger.LogDebug(ex,
                    "Email send attempt {Attempt} failed. Retrying in {DelayMs}ms.",
                    attempt, delay.TotalMilliseconds),
            onExhausted: (ex) =>
            {
                var result = new NotificationResult(false, "Email", recipient, "Failed", 3, ex.Message);
                _logger.LogWarning(ex, "Email delivery exhausted retries. {@Result}", result);
                return result;
            },
            cancellationToken: cancellationToken);
    }
}
