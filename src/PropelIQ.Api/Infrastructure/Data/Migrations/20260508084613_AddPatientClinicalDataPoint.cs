using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientClinicalDataPoint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PatientClinicalDataPoints",
                columns: table => new
                {
                    DataPointId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PatientId = table.Column<string>(type: "text", nullable: false),
                    SourceDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    FieldName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    FieldValue = table.Column<string>(type: "text", nullable: false, comment: "PHI: AES-256 encrypted by application layer before write."),
                    IsDuplicate = table.Column<bool>(type: "boolean", nullable: false),
                    MergedIntoDataPointId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExtractedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    // Embedding stored as text when pgvector is not installed; ALTER to vector(768) when extension is available.
                    Embedding = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientClinicalDataPoints", x => x.DataPointId);
                    table.ForeignKey(
                        name: "FK_PatientClinicalDataPoints_AspNetUsers_PatientId",
                        column: x => x.PatientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientClinicalDataPoints_ClinicalDocuments_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalTable: "ClinicalDocuments",
                        principalColumn: "DocumentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PatientClinicalDataPoints_PatientClinicalDataPoints_MergedI~",
                        column: x => x.MergedIntoDataPointId,
                        principalTable: "PatientClinicalDataPoints",
                        principalColumn: "DataPointId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_MergedIntoDataPointId",
                table: "PatientClinicalDataPoints",
                column: "MergedIntoDataPointId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_PatientId",
                table: "PatientClinicalDataPoints",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_SourceDocumentId",
                table: "PatientClinicalDataPoints",
                column: "SourceDocumentId");

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                  IF EXISTS (SELECT 1 FROM pg_extension WHERE extname = 'vector') THEN
                    -- Upgrade Embedding column to native vector type and create HNSW index
                    ALTER TABLE "PatientClinicalDataPoints"
                      ALTER COLUMN "Embedding" TYPE vector(768) USING NULL;
                    EXECUTE 'CREATE INDEX IF NOT EXISTS "IX_PatientClinicalDataPoints_Embedding_Cosine"
                      ON "PatientClinicalDataPoints" USING hnsw ("Embedding" vector_cosine_ops)';
                  END IF;
                END;
                $$;
                """,
                suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS \"IX_PatientClinicalDataPoints_Embedding_Cosine\";",
                suppressTransaction: true);

            migrationBuilder.DropTable(
                name: "PatientClinicalDataPoints");
        }
    }
}
