using PropelIQ.Api.Modules.Notifications.Adapters;
using PropelIQ.Api.Modules.Notifications.Configuration;
using PropelIQ.Api.Modules.Notifications.Jobs;
using PropelIQ.Api.Modules.Notifications.Policies;
using PropelIQ.Api.Modules.Notifications.Services;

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
        services.Configure<HighRiskReminderPolicyOptions>(
            config.GetSection("Notifications:HighRiskReminderPolicy"));

        services.AddSingleton<NotificationRetryPolicy>();
        services.AddScoped<IEmailAdapter, MailKitEmailAdapter>();
        services.AddScoped<INotificationDispatchService, NotificationDispatchService>();
        services.AddScoped<IReminderSchedulingService, ReminderSchedulingService>();
        services.AddScoped<IReminderConfigurationService, ReminderConfigurationService>();
        services.AddScoped<IHighRiskReminderDispatchJob, HighRiskReminderDispatchJob>();
        services.AddScoped<IAppointmentConfirmationPdfJob, AppointmentConfirmationPdfJob>();

        var smsProvider = config["Notifications:SmsProvider"] ?? "TextBelt";

        if (smsProvider.Equals("Twilio", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<ISmsAdapter, TwilioSmsAdapter>();
        else
            services.AddScoped<ISmsAdapter, TextBeltSmsAdapter>();

        services.AddHttpClient(); // IHttpClientFactory for TextBeltSmsAdapter

        return services;
    }
}
