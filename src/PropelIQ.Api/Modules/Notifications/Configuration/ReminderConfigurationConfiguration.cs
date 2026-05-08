using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Notifications.Entities;

namespace PropelIQ.Api.Modules.Notifications.Configuration;

public class ReminderConfigurationConfiguration : IEntityTypeConfiguration<ReminderConfiguration>
{
    public void Configure(EntityTypeBuilder<ReminderConfiguration> builder)
    {
        builder.HasKey(r => r.ConfigId);

        builder.Property(r => r.ConfigId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(r => r.AppointmentType)
            .HasConversion<int>();

        builder.Property(r => r.Channel)
            .HasConversion<int>();

        builder.Property(r => r.MessageTemplate)
            .HasColumnType("text")
            .IsRequired();

        builder.Property(r => r.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(r => new { r.AppointmentType, r.ReminderIntervalHours, r.Channel })
            .IsUnique()
            .HasDatabaseName("UX_ReminderConfigurations_Type_Interval_Channel");
    }
}