using ClinIQ.Server.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinIQ.Server.Data;

/// <summary>
/// EF Core DbContext for ClinIQ.
/// Extends <see cref="IdentityDbContext{TUser}"/> so all ASP.NET Core Identity
/// tables (AspNetUsers, AspNetRoles, etc.) are managed here.
///
/// Entities owned by this context:
///   - <see cref="ApplicationUser"/> — via IdentityDbContext
///   - <see cref="PatientProfile"/> — 1:1 PHI sub-record (Patient role only)
///   - <see cref="AuditLog"/> — append-only security event log (DR-004)
///
/// DR-004 enforcement: the PostgreSQL service account used by the application
/// is granted INSERT-only on the AuditLogs table. EF Core has no Update/Delete
/// path for AuditLog — all writes go through <c>AuditLogService.LogAsync()</c>.
/// </summary>
public sealed class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<PatientProfile> PatientProfiles => Set<PatientProfile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureApplicationUser(builder);
        ConfigurePatientProfile(builder);
        ConfigureAuditLog(builder);
    }

    private static void ConfigureApplicationUser(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            // Role column: max 20 chars; values are Patient | Staff | Admin.
            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(u => u.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            // Partial index on RefreshTokenHash — only non-null rows indexed.
            // Enables fast lookup in AuthService.RefreshAsync() (TR-006).
            entity.HasIndex(u => u.RefreshTokenHash)
                .IsUnique()
                .HasFilter("\"RefreshTokenHash\" IS NOT NULL")
                .HasDatabaseName("IX_Users_RefreshTokenHash_NonNull");
        });
    }

    private static void ConfigurePatientProfile(ModelBuilder builder)
    {
        builder.Entity<PatientProfile>(entity =>
        {
            entity.HasKey(p => p.Id);

            // Unique index on UserId enforces the 1:1 relationship at the DB level.
            entity.HasIndex(p => p.UserId)
                .IsUnique()
                .HasDatabaseName("IX_PatientProfiles_UserId");

            // 1:1 relationship — PatientProfile.UserId → ApplicationUser.Id.
            // No cascade delete: profile must be explicitly removed to avoid
            // accidental data loss on role changes.
            entity.HasOne(p => p.User)
                .WithOne(u => u.PatientProfile)
                .HasForeignKey<PatientProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // PHI columns: service layer encrypts via IDataProtector before write.
            // Max length accommodates encrypted ciphertext (base64-encoded AES output).
            entity.Property(p => p.DateOfBirth).HasMaxLength(512);
            entity.Property(p => p.InsuranceId).HasMaxLength(512);
            entity.Property(p => p.Gender).HasMaxLength(50);
            entity.Property(p => p.PreferredLanguage).HasMaxLength(50);
            entity.Property(p => p.InsuranceName).HasMaxLength(256);
            entity.Property(p => p.EmergencyContact).HasMaxLength(512);
        });
    }

    private static void ConfigureAuditLog(ModelBuilder builder)
    {
        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);

            // Required columns.
            entity.Property(a => a.Action).IsRequired().HasMaxLength(64);
            entity.Property(a => a.ResourceType).IsRequired().HasMaxLength(64);

            // Optional columns.
            entity.Property(a => a.UserId).HasMaxLength(450);
            entity.Property(a => a.ResourceId).HasMaxLength(450);
            entity.Property(a => a.IpAddress).HasMaxLength(45);    // IPv6 max
            entity.Property(a => a.UserAgent).HasMaxLength(512);
            entity.Property(a => a.AdditionalContext).HasColumnType("jsonb");

            // Index for querying events by user or by action type.
            entity.HasIndex(a => a.UserId).HasDatabaseName("IX_AuditLogs_UserId");
            entity.HasIndex(a => a.Action).HasDatabaseName("IX_AuditLogs_Action");
            entity.HasIndex(a => a.Timestamp).HasDatabaseName("IX_AuditLogs_Timestamp");

            // No FK to AspNetUsers — DR-004 compliance.
            // No navigation property back to ApplicationUser (intentional).
        });
    }
}
