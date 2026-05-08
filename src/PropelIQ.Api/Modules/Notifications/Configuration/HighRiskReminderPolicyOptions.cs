using PropelIQ.Api.Modules.Notifications.Enums;

namespace PropelIQ.Api.Modules.Notifications.Configuration;

public sealed class HighRiskReminderPolicyOptions
{
    public bool Enabled { get; set; } = true;

    public List<int> AdditionalIntervalsHours { get; set; } = [48, 12];

    public List<NotificationChannel> AdditionalChannels { get; set; } = [NotificationChannel.SMS];
}
