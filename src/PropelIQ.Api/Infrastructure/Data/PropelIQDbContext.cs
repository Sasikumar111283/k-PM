using Microsoft.EntityFrameworkCore;

namespace PropelIQ.Api.Infrastructure.Data;

/// <summary>
/// PropelIQ primary EF Core DbContext for all domain entities and database operations.
/// Configured to use PostgreSQL 16 with pgvector support for 768-dimension embeddings (Clinical BERT).
/// Entity DbSets are added progressively in later stories.
/// </summary>
public class PropelIQDbContext : DbContext
{
    public PropelIQDbContext(DbContextOptions<PropelIQDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}
