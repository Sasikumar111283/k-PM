using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations;

public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Enable pgvector extension before any vector column creation.
        // Wrapped in a DO block so startup succeeds on systems where pgvector is not installed.
        migrationBuilder.Sql("""
            DO $$
            BEGIN
              CREATE EXTENSION IF NOT EXISTS vector;
            EXCEPTION WHEN OTHERS THEN
              RAISE NOTICE 'pgvector extension not available on this system, skipping.';
            END;
            $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally do not drop extension in Down to avoid breaking dependent migrations.
    }
}
