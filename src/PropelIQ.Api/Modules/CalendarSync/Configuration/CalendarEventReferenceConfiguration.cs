using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.CalendarSync.Models;
using PropelIQ.Api.Modules.Scheduling.Entities;

namespace PropelIQ.Api.Modules.CalendarSync.Configuration;

public sealed class CalendarEventReferenceConfiguration : IEntityTypeConfiguration<CalendarEventReference>
{
    public void Configure(EntityTypeBuilder<CalendarEventReference> builder)
    {
        builder.HasKey(x => x.EventReferenceId);

        builder.Property(x => x.EventReferenceId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Provider)
            .HasConversion<int>();

        builder.Property(x => x.ExternalEventId)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.ExternalCalendarId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.LastSyncStatus)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.LastSyncError)
            .HasMaxLength(512)
            .IsRequired(false);

        builder.HasOne<Appointment>()
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AppointmentId, x.Provider })
            .IsUnique()
            .HasDatabaseName("UX_CalendarEventReferences_AppointmentId_Provider");
    }
}
