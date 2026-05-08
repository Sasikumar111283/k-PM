using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Modules.Scheduling.Entities;

namespace PropelIQ.Api.Modules.Scheduling.Configuration;

public class InsuranceRecordConfiguration : IEntityTypeConfiguration<InsuranceRecord>
{
    public void Configure(EntityTypeBuilder<InsuranceRecord> builder)
    {
        builder.HasKey(r => r.InsuranceRecordId);

        builder.Property(r => r.InsuranceRecordId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(r => r.ProviderName)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(r => r.MemberId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(r => r.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(r => r.ProviderName)
            .HasDatabaseName("IX_InsuranceRecords_ProviderName");
    }
}