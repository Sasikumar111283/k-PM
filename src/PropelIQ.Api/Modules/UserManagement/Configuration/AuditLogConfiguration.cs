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
    }
}