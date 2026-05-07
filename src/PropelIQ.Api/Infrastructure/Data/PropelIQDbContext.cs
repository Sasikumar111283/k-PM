using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Modules.UserManagement.Entities;

namespace PropelIQ.Api.Infrastructure.Data;

/// <summary>
/// PropelIQ primary EF Core DbContext for all domain entities and database operations.
/// Extends IdentityDbContext to include ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, etc.).
/// Configured to use PostgreSQL 16 with pgvector support for 768-dimension embeddings (Clinical BERT).
/// Entity DbSets are added progressively in later stories.
/// </summary>
public class PropelIQDbContext : IdentityDbContext<AppUser>
{
    public PropelIQDbContext(DbContextOptions<PropelIQDbContext> options)
        : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique index on token hash — enables O(1) lookup and prevents duplicate storage
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();

        // Non-unique index on FamilyId — enables efficient family-wide revocation on replay
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(t => t.FamilyId);
    }
}
