using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

public class IntakeRecordConfiguration : IEntityTypeConfiguration<IntakeRecord>
{
    public void Configure(EntityTypeBuilder<IntakeRecord> builder)
    {
        builder.HasKey(i => i.IntakeId);

        builder.Property(i => i.IntakeId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(i => i.Source)
            .HasConversion<int>();

        // PostgreSQL JSONB: binary JSON, validates structure on write, supports path indexing (AC-4)
        builder.Property(i => i.Vitals)
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.Property(i => i.MedicalHistory)
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.Property(i => i.Medications)
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.Property(i => i.Allergies)
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.Property(i => i.Symptoms)
            .HasColumnType("jsonb")
            .IsRequired(false);

        // DB-level default false — no automatic confirmation side-effect on AI records (AC-3)
        builder.Property(i => i.IsConfirmedByPatient)
            .HasDefaultValue(false);

        // Restrict: Appointment cannot be deleted while a linked IntakeRecord exists (edge case)
        builder.HasOne(i => i.Appointment)
            .WithOne()
            .HasForeignKey<IntakeRecord>(i => i.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
