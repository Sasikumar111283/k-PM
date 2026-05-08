using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicalConflict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClinicalConflicts",
                columns: table => new
                {
                    ConflictId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PatientId = table.Column<string>(type: "text", nullable: false),
                    ConflictType = table.Column<int>(type: "integer", nullable: false),
                    Severity = table.Column<int>(type: "integer", nullable: false),
                    DataPointId_A = table.Column<Guid>(type: "uuid", nullable: false),
                    DataPointId_B = table.Column<Guid>(type: "uuid", nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsAcknowledged = table.Column<bool>(type: "boolean", nullable: false),
                    AcknowledgedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicalConflicts", x => x.ConflictId);
                    table.ForeignKey(
                        name: "FK_ClinicalConflicts_AspNetUsers_AcknowledgedBy",
                        column: x => x.AcknowledgedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicalConflicts_AspNetUsers_PatientId",
                        column: x => x.PatientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicalConflicts_PatientClinicalDataPoints_DataPointId_A",
                        column: x => x.DataPointId_A,
                        principalTable: "PatientClinicalDataPoints",
                        principalColumn: "DataPointId");
                    table.ForeignKey(
                        name: "FK_ClinicalConflicts_PatientClinicalDataPoints_DataPointId_B",
                        column: x => x.DataPointId_B,
                        principalTable: "PatientClinicalDataPoints",
                        principalColumn: "DataPointId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_AcknowledgedBy",
                table: "ClinicalConflicts",
                column: "AcknowledgedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_DataPointId_A",
                table: "ClinicalConflicts",
                column: "DataPointId_A");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_DataPointId_B",
                table: "ClinicalConflicts",
                column: "DataPointId_B");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_PatientId",
                table: "ClinicalConflicts",
                column: "PatientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicalConflicts");
        }
    }
}
