using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.UserManagement.Entities;
using PropelIQ.Api.Modules.UserManagement.Enums;

namespace PropelIQ.Api.Modules.UserManagement.Configuration;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    private readonly PhiEncryptedConverter _phiEncryptedConverter;
    private readonly NullablePhiEncryptedConverter _nullablePhiEncryptedConverter;

    public AppUserConfiguration(
        PhiEncryptedConverter phiEncryptedConverter,
        NullablePhiEncryptedConverter nullablePhiEncryptedConverter)
    {
        _phiEncryptedConverter = phiEncryptedConverter;
        _nullablePhiEncryptedConverter = nullablePhiEncryptedConverter;
    }

    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        // Identity already configures email indexes; this enforces uniqueness on raw email for DR-001.
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("IX_AspNetUsers_Email");

        builder.Property(u => u.FirstName)
            .HasConversion(_phiEncryptedConverter)
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(u => u.LastName)
            .HasConversion(_phiEncryptedConverter)
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(u => u.PhoneNumber)
            .HasConversion(_nullablePhiEncryptedConverter)
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(u => u.Email)
            .HasConversion(_nullablePhiEncryptedConverter)
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(u => u.DateOfBirth)
            .IsRequired(false);

        builder.Property(u => u.Role)
            .HasConversion<int>()
            .HasDefaultValue(UserRole.Patient);

        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        builder.Property(u => u.LastLoginAt)
            .IsRequired(false);
    }
}