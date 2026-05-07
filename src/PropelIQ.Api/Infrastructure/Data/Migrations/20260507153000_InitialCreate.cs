using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations;

public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Enable pgvector extension before any vector column creation.
        migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally do not drop extension in Down to avoid breaking dependent migrations.
    }
}
