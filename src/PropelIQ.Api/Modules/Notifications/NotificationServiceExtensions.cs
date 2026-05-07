using PropelIQ.Api.Modules.Notifications.Adapters;
using PropelIQ.Api.Modules.Notifications.Policies;

namespace PropelIQ.Api.Modules.Notifications;

/// <summary>
/// DI registration extension for notification adapters (TR-011, AC-2).
/// Registers email and SMS adapters based on Notifications:SmsProvider config value.
/// Swapping SMS provider requires only a config change — no code change required.
/// </summary>
public static class NotificationServiceExtensions
{
    public static IServiceCollection AddNotificationAdapters(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.AddSingleton<NotificationRetryPolicy>();
        services.AddScoped<IEmailAdapter, MailKitEmailAdapter>();

        var smsProvider = config["Notifications:SmsProvider"] ?? "TextBelt";

        if (smsProvider.Equals("Twilio", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<ISmsAdapter, TwilioSmsAdapter>();
        else
            services.AddScoped<ISmsAdapter, TextBeltSmsAdapter>();

        services.AddHttpClient(); // IHttpClientFactory for TextBeltSmsAdapter

        return services;
    }
}
