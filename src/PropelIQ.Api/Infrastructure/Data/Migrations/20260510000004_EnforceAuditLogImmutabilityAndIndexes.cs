using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnforceAuditLogImmutabilityAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"REVOKE ALL ON TABLE ""AuditLogs"" FROM PUBLIC;
GRANT SELECT, INSERT ON TABLE ""AuditLogs"" TO audit_writer;
REVOKE UPDATE, DELETE, TRUNCATE ON TABLE ""AuditLogs"" FROM audit_writer;");

            migrationBuilder.Sql(
                @"CREATE OR REPLACE FUNCTION auditlogs_reject_mutation()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION 'AuditLogs is immutable: % not permitted', TG_OP
        USING ERRCODE = '42501';
END;
$$;",
                suppressTransaction: false);

            migrationBuilder.Sql(
                @"DROP TRIGGER IF EXISTS tr_auditlogs_reject_update ON ""AuditLogs"";
CREATE TRIGGER tr_auditlogs_reject_update
BEFORE UPDATE ON ""AuditLogs""
FOR EACH ROW
EXECUTE FUNCTION auditlogs_reject_mutation();");

            migrationBuilder.Sql(
                @"DROP TRIGGER IF EXISTS tr_auditlogs_reject_delete ON ""AuditLogs"";
CREATE TRIGGER tr_auditlogs_reject_delete
BEFORE DELETE ON ""AuditLogs""
FOR EACH ROW
EXECUTE FUNCTION auditlogs_reject_mutation();");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorRole_Action_Timestamp",
                table: "AuditLogs",
                columns: new[] { "ActorRole", "Action", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityId_Timestamp",
                table: "AuditLogs",
                columns: new[] { "EntityId", "Timestamp" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_ActorRole_Action_Timestamp",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_EntityId_Timestamp",
                table: "AuditLogs");

            migrationBuilder.Sql(
                @"DROP TRIGGER IF EXISTS tr_auditlogs_reject_update ON ""AuditLogs"";
DROP TRIGGER IF EXISTS tr_auditlogs_reject_delete ON ""AuditLogs"";
DROP FUNCTION IF EXISTS auditlogs_reject_mutation();");

            migrationBuilder.Sql(
                @"REVOKE SELECT, INSERT ON TABLE ""AuditLogs"" FROM audit_writer;
GRANT INSERT ON TABLE ""AuditLogs"" TO audit_writer;",
                suppressTransaction: false);
        }
    }
}
