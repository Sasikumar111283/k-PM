using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

public class ClinicalDocumentConfiguration : IEntityTypeConfiguration<ClinicalDocument>
{
    private readonly PhiEncryptedConverter _phiEncryptedConverter;

    public ClinicalDocumentConfiguration(PhiEncryptedConverter phiEncryptedConverter)
    {
        _phiEncryptedConverter = phiEncryptedConverter;
    }

    public void Configure(EntityTypeBuilder<ClinicalDocument> builder)
    {
        builder.HasKey(d => d.DocumentId);

        builder.Property(d => d.DocumentId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(d => d.FileName)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(d => d.FileSizeBytes)
            .IsRequired();

        builder.Property(d => d.StoragePath)
            .HasColumnType("text")
            .HasConversion(_phiEncryptedConverter)
            .IsRequired();

        builder.Property(d => d.ProcessingStatus)
            .HasConversion<int>()
            .HasDefaultValue(DocumentProcessingStatus.Queued);

        builder.Property(d => d.ProcessingCompletedAt)
            .IsRequired(false);

        builder.HasOne(d => d.Patient)
            .WithMany()
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Uploader)
            .WithMany()
            .HasForeignKey(d => d.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
