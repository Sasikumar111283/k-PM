namespace PropelIQ.Api.Modules.Notifications.Validators;

/// <summary>
/// Validates SMTP configuration at startup (edge case requirement).
/// Returns false and emits LogError if any required key is missing or blank.
/// Does not abort application startup — email is simply disabled.
/// </summary>
public static class SmtpConfigValidator
{
    private static readonly string[] RequiredKeys =
    [
        "Notifications:Smtp:Host",
        "Notifications:Smtp:Username",
        "Notifications:Smtp:Password",
        "Notifications:Smtp:FromAddress"
    ];

    public static bool Validate(IConfiguration config, ILogger logger)
    {
        var missing = RequiredKeys
            .Where(key => string.IsNullOrWhiteSpace(config[key]))
            .ToList();

        if (missing.Count > 0)
        {
            logger.LogError(
                "SMTP configuration is incomplete. Missing keys: {Keys}. Email dispatch is disabled.",
                string.Join(", ", missing));
            return false;
        }

        logger.LogInformation("SMTP configuration validated. Email dispatch is enabled.");
        return true;
    }
}
