using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.CalendarSync.Models;

namespace PropelIQ.Api.Modules.CalendarSync.Configuration;

public sealed class CalendarConnectionConfiguration : IEntityTypeConfiguration<CalendarConnection>
{
    private readonly NullablePhiEncryptedConverter _nullablePhiEncryptedConverter;

    public CalendarConnectionConfiguration(NullablePhiEncryptedConverter nullablePhiEncryptedConverter)
    {
        _nullablePhiEncryptedConverter = nullablePhiEncryptedConverter;
    }

    public void Configure(EntityTypeBuilder<CalendarConnection> builder)
    {
        builder.HasKey(x => x.ConnectionId);

        builder.Property(x => x.ConnectionId)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Provider)
            .HasConversion<int>();

        builder.Property(x => x.PatientId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.AccessToken)
            .HasConversion(_nullablePhiEncryptedConverter)
            .HasMaxLength(2048)
            .IsRequired();

        builder.Property(x => x.RefreshToken)
            .HasConversion(_nullablePhiEncryptedConverter)
            .HasMaxLength(2048)
            .IsRequired(false);

        builder.Property(x => x.LastFailureCode)
            .HasMaxLength(128)
            .IsRequired(false);

        builder.HasIndex(x => new { x.PatientId, x.Provider })
            .IsUnique()
            .HasDatabaseName("UX_CalendarConnections_PatientId_Provider");
    }
}
