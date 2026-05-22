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
    private readonly NullableEncryptedDateOnlyConverter _nullableEncryptedDateOnlyConverter;

    public AppUserConfiguration(
        PhiEncryptedConverter phiEncryptedConverter,
        NullablePhiEncryptedConverter nullablePhiEncryptedConverter,
        NullableEncryptedDateOnlyConverter nullableEncryptedDateOnlyConverter)
    {
        _phiEncryptedConverter = phiEncryptedConverter;
        _nullablePhiEncryptedConverter = nullablePhiEncryptedConverter;
        _nullableEncryptedDateOnlyConverter = nullableEncryptedDateOnlyConverter;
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

        // DateOfBirth is PHI and must be encrypted (FR-004)
        builder.Property(u => u.DateOfBirth)
            .HasConversion(_nullableEncryptedDateOnlyConverter)
            .IsRequired(false);

        // BiologicalSex is PHI and must be encrypted (FR-004)
        builder.Property(u => u.BiologicalSex)
            .HasConversion(_nullablePhiEncryptedConverter)
            .HasMaxLength(512)
            .IsRequired(false);

        // Address is PHI and must be encrypted (FR-004)
        builder.Property(u => u.Address)
            .HasConversion(_nullablePhiEncryptedConverter)
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(u => u.EmailRemindersEnabled)
            .HasDefaultValue(true);

        builder.Property(u => u.SmsRemindersEnabled)
            .HasDefaultValue(false);

        builder.Property(u => u.Role)
            .HasConversion<int>()
            .HasDefaultValue(UserRole.Patient);

        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        builder.Property(u => u.LastLoginAt)
            .IsRequired(false);
    }
}