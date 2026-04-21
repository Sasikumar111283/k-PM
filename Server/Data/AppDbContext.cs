using ClinIQ.Server.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClinIQ.Server.Data;

/// <summary>
/// EF Core DbContext for the ClinIQ application.
/// Full entity configuration, indexes, and constraints applied in task_003.
/// This stub enables Program.cs DI registration and service compilation
/// while task_003 adds the complete migration set.
/// </summary>
public sealed class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Full entity configuration is added in task_003 (InitialAuthSchema migration).
        // AuditLog: no delete/update EF operations — enforced via DB-level service account grants (DR-004).
        builder.Entity<AuditLog>().HasKey(a => a.Id);
    }
}
