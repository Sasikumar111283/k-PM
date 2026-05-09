using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

public class PatientClinicalDataPointConfiguration : IEntityTypeConfiguration<PatientClinicalDataPoint>
{
    private readonly PhiEncryptedConverter _phiEncryptedConverter;

    public PatientClinicalDataPointConfiguration(PhiEncryptedConverter phiEncryptedConverter)
    {
        _phiEncryptedConverter = phiEncryptedConverter;
    }

    public void Configure(EntityTypeBuilder<PatientClinicalDataPoint> builder)
    {
        builder.HasKey(d => d.DataPointId);

        builder.Property(d => d.DataPointId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(d => d.Category)
            .HasConversion<int>();

        builder.Property(d => d.FieldName)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(d => d.FieldValue)
            .HasColumnType("text")
            .HasConversion(_phiEncryptedConverter)
            .IsRequired();

        builder.Property(d => d.IsDedupPending)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(d => d.Embedding)
            .HasColumnType("vector(768)")
            .IsRequired(false);

        builder.HasOne(d => d.Patient)
            .WithMany()
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.SourceDocument)
            .WithMany()
            .HasForeignKey(d => d.SourceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Self-reference for duplicate merge chain, intentionally non-cascading
        builder.HasOne(d => d.MergedInto)
            .WithMany()
            .HasForeignKey(d => d.MergedIntoDataPointId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
