using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds ProcessingRunId and SuggestedAt columns to MedicalCodeSuggestions.
    /// Creates run-scoped idempotency index (partial unique), and two query indexes
    /// for efficient staff review queue retrieval (AC-1, AC-2, AC-5 / DR-008).
    ///
    /// Backward-compatible: ProcessingRunId is nullable; SuggestedAt defaults to NOW()
    /// so existing rows receive a valid timestamp without manual backfill.
    /// </summary>
    public partial class AddMedicalCodeSuggestionRunIdAndIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add ProcessingRunId — nullable for backward compatibility with rows
            // created before run-scoped idempotency was introduced.
            migrationBuilder.AddColumn<string>(
                name: "ProcessingRunId",
                table: "MedicalCodeSuggestions",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            // Add SuggestedAt — defaults to NOW() so all existing rows receive a
            // meaningful timestamp without a separate backfill step.
            migrationBuilder.AddColumn<DateTime>(
                name: "SuggestedAt",
                table: "MedicalCodeSuggestions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()");

            // Partial unique index: prevents duplicate suggestions within the same
            // processing run while allowing multiple NULL ProcessingRunId rows
            // (NULL != NULL in PostgreSQL unique constraints).
            migrationBuilder.Sql(@"
                CREATE UNIQUE INDEX idx_medical_code_suggestion_run_dedup
                ON ""MedicalCodeSuggestions"" (""PatientId"", ""SourceDocumentId"", ""CodeType"", ""CodeValue"", ""ProcessingRunId"")
                WHERE ""ProcessingRunId"" IS NOT NULL;
            ");

            // Supports chronological patient-level suggestion queries (staff panel).
            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_PatientId_SuggestedAt",
                table: "MedicalCodeSuggestions",
                columns: new[] { "PatientId", "SuggestedAt" });

            // Supports action-status queue filters (Pending/Accepted/Rejected).
            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_PatientId_StaffAction",
                table: "MedicalCodeSuggestions",
                columns: new[] { "PatientId", "StaffAction" });

            // Composite index for the staff review queue ordered by confidence score DESC.
            // Enables efficient retrieval of Pending suggestions ranked by confidence.
            migrationBuilder.Sql(@"
                CREATE INDEX idx_medical_code_suggestion_staff_review
                ON ""MedicalCodeSuggestions"" (""PatientId"", ""StaffAction"", ""ConfidenceScore"" DESC, ""ReviewedAt"");
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS idx_medical_code_suggestion_staff_review;");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS idx_medical_code_suggestion_run_dedup;");

            migrationBuilder.DropIndex(
                name: "IX_MedicalCodeSuggestions_PatientId_StaffAction",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropIndex(
                name: "IX_MedicalCodeSuggestions_PatientId_SuggestedAt",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropColumn(
                name: "SuggestedAt",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropColumn(
                name: "ProcessingRunId",
                table: "MedicalCodeSuggestions");
        }
    }
}
