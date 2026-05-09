using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiPipelineHealthState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ai_pipeline_health_states",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    state = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    consecutive_failure_count = table.Column<int>(type: "integer", nullable: false),
                    last_failure_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    opened_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_transition_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    transition_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_alert_active = table.Column<bool>(type: "boolean", nullable: false),
                    alert_created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    acknowledged_by_user_id = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    acknowledged_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    acknowledgment_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_pipeline_health_states", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "idx_ai_health_alert_active",
                table: "ai_pipeline_health_states",
                column: "is_alert_active");

            migrationBuilder.CreateIndex(
                name: "idx_ai_health_state",
                table: "ai_pipeline_health_states",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "idx_ai_health_transition_time",
                table: "ai_pipeline_health_states",
                column: "last_transition_at_utc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ai_pipeline_health_states");
        }
    }
}
