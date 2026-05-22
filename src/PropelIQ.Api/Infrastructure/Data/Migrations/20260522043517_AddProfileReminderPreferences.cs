using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileReminderPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "AspNetUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BiologicalSex",
                table: "AspNetUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailRemindersEnabled",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "SmsRemindersEnabled",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "BiologicalSex",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmailRemindersEnabled",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SmsRemindersEnabled",
                table: "AspNetUsers");
        }
    }
}
