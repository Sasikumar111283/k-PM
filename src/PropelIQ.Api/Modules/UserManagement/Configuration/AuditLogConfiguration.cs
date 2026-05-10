using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Modules.UserManagement.Configuration;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(a => a.AuditId);

        builder.Property(a => a.AuditId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(a => a.Action)
            .HasConversion<int>();

        builder.Property(a => a.ActorUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(a => a.ActorRole)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.EntityType)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(a => a.EntityId)
            .HasMaxLength(450)
            .IsRequired();

        // EntityId is value-only (no FK) to preserve immutable compliance evidence
        // even when source entities are removed from operational tables.

        builder.Property(a => a.SourceIPAddress)
            .HasMaxLength(45)
            .IsRequired();

        builder.Property(a => a.AdditionalContext)
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.HasIndex(a => a.Timestamp)
            .HasDatabaseName("IX_AuditLogs_Timestamp");

        builder.HasIndex(a => a.ActorUserId)
            .HasDatabaseName("IX_AuditLogs_ActorUserId");

        builder.HasIndex(a => new { a.ActorRole, a.Action, a.Timestamp })
            .HasDatabaseName("IX_AuditLogs_ActorRole_Action_Timestamp");

        builder.HasIndex(a => new { a.EntityId, a.Timestamp })
            .HasDatabaseName("IX_AuditLogs_EntityId_Timestamp");
    }
}