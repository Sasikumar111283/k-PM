using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.AiResilience.Entities;

namespace PropelIQ.Api.Modules.AiResilience.Configuration;

/// <summary>
/// EF Core configuration for AiPipelineHealthState entity.
/// Persists circuit breaker state in PostgreSQL so it survives application restarts.
/// </summary>
public sealed class AiPipelineHealthStateConfiguration : IEntityTypeConfiguration<AiPipelineHealthState>
{
    public void Configure(EntityTypeBuilder<AiPipelineHealthState> builder)
    {
        builder.ToTable("ai_pipeline_health_states");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.State)
            .HasColumnName("state")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.ConsecutiveFailureCount)
            .HasColumnName("consecutive_failure_count")
            .IsRequired();

        builder.Property(e => e.LastFailureAtUtc)
            .HasColumnName("last_failure_at_utc");

        builder.Property(e => e.OpenedAtUtc)
            .HasColumnName("opened_at_utc");

        builder.Property(e => e.LastTransitionAtUtc)
            .HasColumnName("last_transition_at_utc")
            .IsRequired();

        builder.Property(e => e.TransitionReason)
            .HasColumnName("transition_reason")
            .HasMaxLength(500);

        builder.Property(e => e.IsAlertActive)
            .HasColumnName("is_alert_active")
            .IsRequired();

        builder.Property(e => e.AlertCreatedAtUtc)
            .HasColumnName("alert_created_at_utc");

        builder.Property(e => e.AcknowledgedByUserId)
            .HasColumnName("acknowledged_by_user_id")
            .HasMaxLength(450);

        builder.Property(e => e.AcknowledgedAtUtc)
            .HasColumnName("acknowledged_at_utc");

        builder.Property(e => e.AcknowledgmentReason)
            .HasColumnName("acknowledgment_reason")
            .HasMaxLength(500);

        // Indexes for common queries
        builder.HasIndex(e => e.State)
            .HasDatabaseName("idx_ai_health_state");

        builder.HasIndex(e => e.IsAlertActive)
            .HasDatabaseName("idx_ai_health_alert_active");

        builder.HasIndex(e => e.LastTransitionAtUtc)
            .HasDatabaseName("idx_ai_health_transition_time");
    }
}
