using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Notifications.Entities;
using PropelIQ.Api.Modules.Notifications.Enums;

namespace PropelIQ.Api.Modules.Notifications.Configuration;

public class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
{
    public void Configure(EntityTypeBuilder<NotificationLog> builder)
    {
        builder.HasKey(n => n.NotificationId);

        builder.Property(n => n.NotificationId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(n => n.Channel)
            .HasConversion<int>();

        builder.Property(n => n.MessageType)
            .HasConversion<int>();

        builder.Property(n => n.Status)
            .HasConversion<int>()
            .HasDefaultValue(NotificationStatus.Pending);

        builder.Property(n => n.AttemptCount)
            .HasDefaultValue(0);

        builder.Property(n => n.RecipientContact)
            .HasMaxLength(320)
            .IsRequired();

        builder.Property(n => n.LastAttemptAt)
            .IsRequired(false);

        builder.Property(n => n.ReminderIntervalHours)
            .IsRequired(false);

        builder.Property(n => n.IsHighRiskExtraReminder)
            .HasDefaultValue(false);

        builder.Property(n => n.AttemptContext)
            .HasMaxLength(128)
            .IsRequired(false);

        builder.HasOne(n => n.Appointment)
            .WithMany()
            .HasForeignKey(n => n.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(n => n.AppointmentId)
            .HasDatabaseName("IX_NotificationLogs_AppointmentId");
    }
}