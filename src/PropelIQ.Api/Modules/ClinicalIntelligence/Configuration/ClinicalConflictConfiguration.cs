using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

public class ClinicalConflictConfiguration : IEntityTypeConfiguration<ClinicalConflict>
{
    public void Configure(EntityTypeBuilder<ClinicalConflict> builder)
    {
        builder.HasKey(c => c.ConflictId);

        builder.Property(c => c.ConflictId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(c => c.ConflictType)
            .HasConversion<int>();

        builder.Property(c => c.Severity)
            .HasConversion<int>();

        builder.HasOne(c => c.Patient)
            .WithMany()
            .HasForeignKey(c => c.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Explicit dual FK mapping to the same principal table (PatientClinicalDataPoints)
        builder.HasOne(c => c.DataPointA)
            .WithMany()
            .HasForeignKey(c => c.DataPointId_A)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(c => c.DataPointB)
            .WithMany()
            .HasForeignKey(c => c.DataPointId_B)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(c => c.Acknowledger)
            .WithMany()
            .HasForeignKey(c => c.AcknowledgedBy)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
