using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Adds the optional RejectReason column to MedicalCodeSuggestions.
    /// RejectReason is nullable: only populated when StaffAction = Rejected (AC-2 / us_044).
    /// No index is added — reject-reason lookup is always subordinate to a SuggestionId fetch.
    /// </summary>
    public partial class AddMedicalCodeSuggestionRejectReason : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "MedicalCodeSuggestions",
                type: "character varying(1024)",
                maxLength: 1024,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "MedicalCodeSuggestions");
        }
    }
}
