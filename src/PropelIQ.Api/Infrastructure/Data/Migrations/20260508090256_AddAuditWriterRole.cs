using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditWriterRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'audit_writer') THEN
        CREATE ROLE audit_writer;
    END IF;
END
$$;",
                suppressTransaction: true);

            migrationBuilder.Sql(
                @"REVOKE ALL ON ""AuditLogs"" FROM PUBLIC;
GRANT INSERT ON ""AuditLogs"" TO audit_writer;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"REVOKE INSERT ON ""AuditLogs"" FROM audit_writer;
GRANT ALL ON ""AuditLogs"" TO PUBLIC;");
        }
    }
}
