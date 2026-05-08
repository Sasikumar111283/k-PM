using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Documents.Entities;

namespace PropelIQ.Api.Modules.Documents.Configuration;

public class AppointmentConfirmationDocumentConfiguration : IEntityTypeConfiguration<AppointmentConfirmationDocument>
{
    public void Configure(EntityTypeBuilder<AppointmentConfirmationDocument> builder)
    {
        builder.HasKey(x => x.DocumentId);

        builder.Property(x => x.DocumentId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.FileName)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.DocumentBytes)
            .HasColumnType("bytea")
            .IsRequired();

        builder.Property(x => x.StorageProvider)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.Sha256Hash)
            .HasMaxLength(64)
            .IsRequired(false);

        builder.HasOne(x => x.Appointment)
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.AppointmentId)
            .IsUnique()
            .HasDatabaseName("IX_AppointmentConfirmationDocuments_AppointmentId");

        builder.HasIndex(x => x.GeneratedAtUtc)
            .HasDatabaseName("IX_AppointmentConfirmationDocuments_GeneratedAtUtc");

        builder.ToTable("AppointmentConfirmationDocuments");
    }
}
