using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Scheduling.Entities;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Scheduling.Configuration;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    private const int LateArrivalNoteMaxLength = 512;

    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.HasKey(a => a.AppointmentId);

        builder.Property(a => a.AppointmentId)
            .HasDefaultValueSql("gen_random_uuid()");

        // xmin optimistic concurrency on Appointment (DR-002, NFR-015)
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsRowVersion();

        // Restrict: deleting a user must not silently remove appointments
        builder.HasOne(a => a.Patient)
            .WithMany()
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict: deleting a slot must not silently remove appointments
        builder.HasOne(a => a.Slot)
            .WithMany(s => s.Appointments)
            .HasForeignKey(a => a.SlotId)
            .OnDelete(DeleteBehavior.Restrict);

        // SetNull: if preferred slot is deleted, preference is cleared (not the appointment)
        builder.HasOne(a => a.PreferredSlot)
            .WithMany(s => s.PreferredByAppointments)
            .HasForeignKey(a => a.PreferredSlotId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        // 4 decimal places for AI-predicted probability (EP-006)
        builder.Property(a => a.NoShowRiskScore)
            .HasColumnType("decimal(5,4)")
            .IsRequired(false);

        builder.Property(a => a.NoShowRiskLevel)
            .HasConversion<int>()
            .IsRequired(false);

        builder.Property(a => a.IsNewPatient)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(a => a.AppointmentType)
            .HasConversion<int>();

        builder.Property(a => a.Status)
            .HasConversion<int>()
            .HasDefaultValue(AppointmentStatus.Draft);

        builder.Property(a => a.ArrivedAt)
            .IsRequired(false);

        builder.Property(a => a.LateArrivalNote)
            .HasMaxLength(LateArrivalNoteMaxLength)
            .HasColumnType("text")
            .IsRequired(false);

        builder.HasIndex(a => new { a.Status, a.ArrivedAt })
            .HasDatabaseName("IX_Appointments_Status_ArrivedAt");

        builder.Property(a => a.InsurancePreCheckResult)
            .HasMaxLength(64)
            .HasColumnType("text")
            .IsRequired(false);
    }
}
