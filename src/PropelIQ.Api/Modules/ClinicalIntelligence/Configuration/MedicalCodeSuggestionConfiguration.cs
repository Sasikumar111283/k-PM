using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

public class MedicalCodeSuggestionConfiguration : IEntityTypeConfiguration<MedicalCodeSuggestion>
{
    public void Configure(EntityTypeBuilder<MedicalCodeSuggestion> builder)
    {
        builder.HasKey(s => s.SuggestionId);

        builder.Property(s => s.SuggestionId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(s => s.CodeType)
            .HasConversion<int>();

        builder.Property(s => s.StaffAction)
            .HasConversion<int>()
            .HasDefaultValue(StaffCodeAction.Pending);

        builder.Property(s => s.ConfidenceScore)
            .HasColumnType("decimal(5,4)");

        builder.Property(s => s.CodeValue)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(s => s.CodeDescription)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(s => s.StaffSubstituteCode)
            .HasMaxLength(64)
            .IsRequired(false);

        builder.Property(s => s.RejectReason)
            .HasMaxLength(1024)
            .IsRequired(false);

        builder.Property(s => s.ProcessingRunId)
            .HasMaxLength(128)
            .IsRequired(false);

        builder.Property(s => s.SuggestedAt)
            .IsRequired();

        builder.Property(s => s.ReviewedAt)
            .IsRequired(false);

        builder.HasOne(s => s.Patient)
            .WithMany()
            .HasForeignKey(s => s.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.SourceDocument)
            .WithMany()
            .HasForeignKey(s => s.SourceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Reviewer)
            .WithMany()
            .HasForeignKey(s => s.ReviewedBy)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
