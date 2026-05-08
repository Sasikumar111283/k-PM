using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicalCodeSuggestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MedicalCodeSuggestions",
                columns: table => new
                {
                    SuggestionId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PatientId = table.Column<string>(type: "text", nullable: false),
                    SourceDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodeType = table.Column<int>(type: "integer", nullable: false),
                    CodeValue = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CodeDescription = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "numeric(5,4)", nullable: false),
                    ExtractedTextSnippet = table.Column<string>(type: "text", nullable: false),
                    StaffAction = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    StaffSubstituteCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ReviewedBy = table.Column<string>(type: "text", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicalCodeSuggestions", x => x.SuggestionId);
                    table.ForeignKey(
                        name: "FK_MedicalCodeSuggestions_AspNetUsers_PatientId",
                        column: x => x.PatientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicalCodeSuggestions_AspNetUsers_ReviewedBy",
                        column: x => x.ReviewedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MedicalCodeSuggestions_ClinicalDocuments_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalTable: "ClinicalDocuments",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_PatientId",
                table: "MedicalCodeSuggestions",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_ReviewedBy",
                table: "MedicalCodeSuggestions",
                column: "ReviewedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_SourceDocumentId",
                table: "MedicalCodeSuggestions",
                column: "SourceDocumentId");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicalCodeSuggestions");

        }
    }
}
