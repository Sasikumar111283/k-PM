using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Creates the AiPipelineSloMetrics table for persisting per-document pipeline timing data.
    /// Supports p95 SLO computation of the OCR → NLP → code-suggestion path (AC-4 / FR-040 / AIR-Q02).
    ///
    /// One row per processing attempt including failed/schema-invalid runs.
    /// Failure rows have IsSuccess=false and a FailureReason; TotalPipelineDurationMs is null.
    /// This ensures the SLO metric trail is complete even when no suggestion rows are written.
    /// </summary>
    public partial class AddAiPipelineSloMetricTable : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiPipelineSloMetrics",
                columns: table => new
                {
                    MetricId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PatientId = table.Column<string>(type: "text", nullable: false),
                    SourceDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessingRunId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    DocumentUploadedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SuggestionReadyAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TotalPipelineDurationMs = table.Column<double>(type: "double precision", nullable: true),
                    OcrDurationMs = table.Column<double>(type: "double precision", nullable: true),
                    NlpDurationMs = table.Column<double>(type: "double precision", nullable: true),
                    CodeSuggestionDurationMs = table.Column<double>(type: "double precision", nullable: true),
                    IsSuccess = table.Column<bool>(type: "boolean", nullable: false),
                    FailureReason = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    SuggestionsAccepted = table.Column<int>(type: "integer", nullable: false),
                    SuggestionsDiscarded = table.Column<int>(type: "integer", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiPipelineSloMetrics", x => x.MetricId);
                    table.ForeignKey(
                        name: "FK_AiPipelineSloMetrics_ClinicalDocuments_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalTable: "ClinicalDocuments",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                });

            // Primary p95 query index: filters by time window and success status.
            // Example p95 query:
            //   SELECT PERCENTILE_CONT(0.95) WITHIN GROUP (ORDER BY "TotalPipelineDurationMs")
            //   FROM "AiPipelineSloMetrics"
            //   WHERE "IsSuccess" = true AND "RecordedAtUtc" >= NOW() - INTERVAL '7 days';
            migrationBuilder.CreateIndex(
                name: "idx_ai_slo_metric_window_p95",
                table: "AiPipelineSloMetrics",
                columns: new[] { "RecordedAtUtc", "IsSuccess" });

            // Supports per-patient audit trail of pipeline runs.
            migrationBuilder.CreateIndex(
                name: "idx_ai_slo_metric_patient_timeline",
                table: "AiPipelineSloMetrics",
                columns: new[] { "PatientId", "RecordedAtUtc" });

            // Partial index for correlating SLO metric rows with MedicalCodeSuggestion rows by run.
            migrationBuilder.Sql(@"
                CREATE INDEX idx_ai_slo_metric_processing_run
                ON ""AiPipelineSloMetrics"" (""ProcessingRunId"")
                WHERE ""ProcessingRunId"" IS NOT NULL;
            ");

            // FK support index for SourceDocumentId.
            migrationBuilder.CreateIndex(
                name: "IX_AiPipelineSloMetrics_SourceDocumentId",
                table: "AiPipelineSloMetrics",
                column: "SourceDocumentId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiPipelineSloMetrics");
        }
    }
}
