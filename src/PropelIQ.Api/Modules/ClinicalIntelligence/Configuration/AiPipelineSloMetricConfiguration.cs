using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Configuration;

/// <summary>
/// EF Core entity configuration for <see cref="AiPipelineSloMetric"/>.
/// Defines column types, constraints, and index strategy for pipeline SLO observability queries.
/// </summary>
public sealed class AiPipelineSloMetricConfiguration : IEntityTypeConfiguration<AiPipelineSloMetric>
{
    public void Configure(EntityTypeBuilder<AiPipelineSloMetric> builder)
    {
        builder.HasKey(m => m.MetricId);

        builder.Property(m => m.MetricId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(m => m.PatientId)
            .IsRequired();

        builder.Property(m => m.SourceDocumentId)
            .IsRequired();

        builder.Property(m => m.ProcessingRunId)
            .HasMaxLength(128)
            .IsRequired(false);

        builder.Property(m => m.DocumentUploadedAtUtc)
            .IsRequired();

        builder.Property(m => m.SuggestionReadyAtUtc)
            .IsRequired(false);

        builder.Property(m => m.TotalPipelineDurationMs)
            .IsRequired(false);

        builder.Property(m => m.OcrDurationMs)
            .IsRequired(false);

        builder.Property(m => m.NlpDurationMs)
            .IsRequired(false);

        builder.Property(m => m.CodeSuggestionDurationMs)
            .IsRequired(false);

        builder.Property(m => m.IsSuccess)
            .IsRequired();

        builder.Property(m => m.FailureReason)
            .HasMaxLength(1024)
            .IsRequired(false);

        builder.Property(m => m.SuggestionsAccepted)
            .IsRequired();

        builder.Property(m => m.SuggestionsDiscarded)
            .IsRequired();

        builder.Property(m => m.RecordedAtUtc)
            .IsRequired();

        builder.HasOne(m => m.SourceDocument)
            .WithMany()
            .HasForeignKey(m => m.SourceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Supports p95 computation over rolling time windows (e.g. 24h, 7d):
        // SELECT PERCENTILE_CONT(0.95) WITHIN GROUP (ORDER BY TotalPipelineDurationMs)
        // WHERE IsSuccess = true AND RecordedAtUtc >= NOW() - INTERVAL '7 days'
        builder.HasIndex(m => new { m.RecordedAtUtc, m.IsSuccess })
            .HasDatabaseName("idx_ai_slo_metric_window_p95");

        // Supports per-patient pipeline history audit trail.
        builder.HasIndex(m => new { m.PatientId, m.RecordedAtUtc })
            .HasDatabaseName("idx_ai_slo_metric_patient_timeline");

        // Supports lookup by processing run for correlation with MedicalCodeSuggestions.
        builder.HasIndex(m => m.ProcessingRunId)
            .HasDatabaseName("idx_ai_slo_metric_processing_run")
            .HasFilter("\"ProcessingRunId\" IS NOT NULL");
    }
}
