using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Queue.Entities;

namespace PropelIQ.Api.Modules.Queue.Configuration;

public sealed class SameDayQueueEntryConfiguration : IEntityTypeConfiguration<SameDayQueueEntry>
{
    public void Configure(EntityTypeBuilder<SameDayQueueEntry> builder)
    {
        builder.HasKey(entry => entry.QueueEntryId);

        builder.Property(entry => entry.QueueEntryId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(entry => entry.PatientId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(entry => entry.Status)
            .HasConversion<int>();

        builder.Property(entry => entry.RowVersion)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        builder.HasIndex(entry => new { entry.QueueDate, entry.Status, entry.QueuePosition })
            .IsUnique()
            .HasDatabaseName("IX_SameDayQueue_Date_Status_Position");

        builder.HasIndex(entry => new { entry.AppointmentId, entry.Status })
            .HasDatabaseName("IX_SameDayQueue_Appointment_Status");

        builder.HasIndex(entry => new { entry.PatientId, entry.QueueDate })
            .HasDatabaseName("IX_SameDayQueue_Patient_Date");

        builder.ToTable(table =>
            table.HasCheckConstraint("CK_SameDayQueueEntry_Position_Positive", "\"QueuePosition\" > 0"));
    }
}
