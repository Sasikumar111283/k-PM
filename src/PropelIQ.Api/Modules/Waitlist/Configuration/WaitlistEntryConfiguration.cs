using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Waitlist.Entities;

namespace PropelIQ.Api.Modules.Waitlist.Configuration;

public sealed class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.HasKey(entry => entry.WaitlistEntryId);

        builder.Property(entry => entry.WaitlistEntryId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(entry => entry.AppointmentType)
            .HasConversion<int>();

        builder.Property(entry => entry.Status)
            .HasConversion<int>();

        builder.Property(entry => entry.PatientId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(entry => entry.NotificationAttemptCount)
            .HasDefaultValue(0);

        builder.HasOne(entry => entry.Patient)
            .WithMany()
            .HasForeignKey(entry => entry.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => new { entry.Status, entry.AppointmentType, entry.DesiredFromDate, entry.DesiredToDate, entry.CreatedAtUtc })
            .HasDatabaseName("IX_WaitlistEntries_Status_Type_Window_CreatedAt");

        builder.HasIndex(entry => new { entry.PatientId, entry.Status })
            .HasDatabaseName("IX_WaitlistEntries_PatientId_Status");
    }
}