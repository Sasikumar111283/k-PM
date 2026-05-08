using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInsuranceRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InsuranceRecords",
                columns: table => new
                {
                    InsuranceRecordId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    ProviderName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    MemberId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InsuranceRecords", x => x.InsuranceRecordId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InsuranceRecords_ProviderName",
                table: "InsuranceRecords",
                column: "ProviderName");

            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS \"IX_InsuranceRecords_ProviderName_CI\" " +
                "ON \"InsuranceRecords\" (lower(\"ProviderName\"));");

            migrationBuilder.InsertData(
                table: "InsuranceRecords",
                columns: new[] { "InsuranceRecordId", "ProviderName", "MemberId", "IsActive" },
                values: new object[,]
                {
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000001"), "Blue Shield of California", "BSC-001-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000002"), "Aetna Health Plans", "AET-002-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000003"), "United Healthcare", "UHC-003-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000004"), "Cigna Healthcare", "CIG-004-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000005"), "Humana Inc", "HUM-005-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000006"), "Kaiser Permanente", "KAI-006-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000007"), "Molina Healthcare", "MOL-007-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000008"), "Centene Corporation", "CEN-008-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000009"), "WellCare Health Plans", "WEL-009-DEMO", true },
                    { Guid.Parse("a1b2c3d4-0001-0000-0000-000000000010"), "Anthem Blue Cross", "ANT-010-DEMO", false },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "InsuranceRecords",
                keyColumn: "InsuranceRecordId",
                keyValues: new object[]
                {
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000001"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000002"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000003"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000004"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000005"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000006"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000007"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000008"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000009"),
                    Guid.Parse("a1b2c3d4-0001-0000-0000-000000000010"),
                });

            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS \"IX_InsuranceRecords_ProviderName_CI\";");

            migrationBuilder.DropTable(
                name: "InsuranceRecords");
        }
    }
}
