using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropelIQ.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWaitlistEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PatientClinicalDataPoints_PatientId",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropIndex(
                name: "IX_MedicalCodeSuggestions_PatientId",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropIndex(
                name: "IX_MedicalCodeSuggestions_ReviewedBy",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalConflicts_PatientId",
                table: "ClinicalConflicts");

            migrationBuilder.AlterColumn<string>(
                name: "FieldValue",
                table: "PatientClinicalDataPoints",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldComment: "PHI: AES-256 encrypted by application layer before write.");

            migrationBuilder.AddColumn<bool>(
                name: "IsDedupPending",
                table: "PatientClinicalDataPoints",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AttemptContext",
                table: "NotificationLogs",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHighRiskExtraReminder",
                table: "NotificationLogs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReminderIntervalHours",
                table: "NotificationLogs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Symptoms",
                table: "IntakeRecords",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "StoragePath",
                table: "ClinicalDocuments",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldComment: "PHI: AES-256 encrypted by application layer before write. Plaintext MUST NOT be inserted.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsAcknowledged",
                table: "ClinicalConflicts",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "AcknowledgedBy",
                table: "ClinicalConflicts",
                type: "character varying(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "AspNetUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "AspNetUsers",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DateOfBirth",
                table: "AspNetUsers",
                type: "text",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsNewPatient",
                table: "Appointments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AppointmentConfirmationDocuments",
                columns: table => new
                {
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    DocumentBytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageProvider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Sha256Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    GeneratedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentConfirmationDocuments", x => x.DocumentId);
                    table.ForeignKey(
                        name: "FK_AppointmentConfirmationDocuments_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CalendarConnections",
                columns: table => new
                {
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PatientId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Provider = table.Column<int>(type: "integer", nullable: false),
                    AccessToken = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    RefreshToken = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    AccessTokenExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    LastAuthorizedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastFailureAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastFailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalendarConnections", x => x.ConnectionId);
                });

            migrationBuilder.CreateTable(
                name: "CalendarEventReferences",
                columns: table => new
                {
                    EventReferenceId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<int>(type: "integer", nullable: false),
                    ExternalEventId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ExternalCalendarId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    LastSyncedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSyncStatus = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    LastSyncError = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalendarEventReferences", x => x.EventReferenceId);
                    table.ForeignKey(
                        name: "FK_CalendarEventReferences_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "AppointmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SameDayQueueEntries",
                columns: table => new
                {
                    QueueEntryId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    SlotId = table.Column<Guid>(type: "uuid", nullable: true),
                    QueueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    QueuePosition = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SameDayQueueEntries", x => x.QueueEntryId);
                    table.CheckConstraint("CK_SameDayQueueEntry_Position_Positive", "\"QueuePosition\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "WaitlistEntries",
                columns: table => new
                {
                    WaitlistEntryId = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    PatientId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    DesiredFromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DesiredToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    AppointmentType = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RemovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastNotificationAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastNotificationSlotId = table.Column<Guid>(type: "uuid", nullable: true),
                    NotificationAttemptCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaitlistEntries", x => x.WaitlistEntryId);
                    table.ForeignKey(
                        name: "FK_WaitlistEntries_AspNetUsers_PatientId",
                        column: x => x.PatientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_Category_ExtractedAt",
                table: "PatientClinicalDataPoints",
                columns: new[] { "PatientId", "Category", "ExtractedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_IsDedupPending",
                table: "PatientClinicalDataPoints",
                columns: new[] { "PatientId", "IsDedupPending" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_MergedIntoDataPointId",
                table: "PatientClinicalDataPoints",
                columns: new[] { "PatientId", "MergedIntoDataPointId" });

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_SourceDocumentId_Catego~",
                table: "PatientClinicalDataPoints",
                columns: new[] { "PatientId", "SourceDocumentId", "Category", "FieldName", "FieldValue" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PatientClinicalDataPoint_NoSelfMerge",
                table: "PatientClinicalDataPoints",
                sql: "\"MergedIntoDataPointId\" IS NULL OR \"MergedIntoDataPointId\" <> \"DataPointId\"");

            migrationBuilder.CreateIndex(
                name: "idx_medical_code_suggestion_provider_rate",
                table: "MedicalCodeSuggestions",
                columns: new[] { "ReviewedBy", "StaffAction" });

            migrationBuilder.CreateIndex(
                name: "idx_medical_code_suggestion_recent_rejected",
                table: "MedicalCodeSuggestions",
                columns: new[] { "StaffAction", "ReviewedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalDocuments_ProcessingStatus_UploadedAt",
                table: "ClinicalDocuments",
                columns: new[] { "ProcessingStatus", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_PatientId_ConflictType_DataPointId_A_Data~",
                table: "ClinicalConflicts",
                columns: new[] { "PatientId", "ConflictType", "DataPointId_A", "DataPointId_B" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_PatientId_IsAcknowledged_DetectedAt",
                table: "ClinicalConflicts",
                columns: new[] { "PatientId", "IsAcknowledged", "DetectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorRole_Action_Timestamp",
                table: "AuditLogs",
                columns: new[] { "ActorRole", "Action", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityId_Timestamp",
                table: "AuditLogs",
                columns: new[] { "EntityId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Status_CreatedAt",
                table: "Appointments",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmationDocuments_AppointmentId",
                table: "AppointmentConfirmationDocuments",
                column: "AppointmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentConfirmationDocuments_GeneratedAtUtc",
                table: "AppointmentConfirmationDocuments",
                column: "GeneratedAtUtc");

            migrationBuilder.CreateIndex(
                name: "UX_CalendarConnections_PatientId_Provider",
                table: "CalendarConnections",
                columns: new[] { "PatientId", "Provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CalendarEventReferences_AppointmentId_Provider",
                table: "CalendarEventReferences",
                columns: new[] { "AppointmentId", "Provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SameDayQueue_Appointment_Status",
                table: "SameDayQueueEntries",
                columns: new[] { "AppointmentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_SameDayQueue_Date_Status_CreatedAtUtc",
                table: "SameDayQueueEntries",
                columns: new[] { "QueueDate", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SameDayQueue_Date_Status_Position",
                table: "SameDayQueueEntries",
                columns: new[] { "QueueDate", "Status", "QueuePosition" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SameDayQueue_Patient_Date",
                table: "SameDayQueueEntries",
                columns: new[] { "PatientId", "QueueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_WaitlistEntries_PatientId_Status",
                table: "WaitlistEntries",
                columns: new[] { "PatientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WaitlistEntries_Status_Type_Window_CreatedAt",
                table: "WaitlistEntries",
                columns: new[] { "Status", "AppointmentType", "DesiredFromDate", "DesiredToDate", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppointmentConfirmationDocuments");

            migrationBuilder.DropTable(
                name: "CalendarConnections");

            migrationBuilder.DropTable(
                name: "CalendarEventReferences");

            migrationBuilder.DropTable(
                name: "SameDayQueueEntries");

            migrationBuilder.DropTable(
                name: "WaitlistEntries");

            migrationBuilder.DropIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_Category_ExtractedAt",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_IsDedupPending",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_MergedIntoDataPointId",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropIndex(
                name: "IX_PatientClinicalDataPoints_PatientId_SourceDocumentId_Catego~",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PatientClinicalDataPoint_NoSelfMerge",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropIndex(
                name: "idx_medical_code_suggestion_provider_rate",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropIndex(
                name: "idx_medical_code_suggestion_recent_rejected",
                table: "MedicalCodeSuggestions");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalDocuments_ProcessingStatus_UploadedAt",
                table: "ClinicalDocuments");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalConflicts_PatientId_ConflictType_DataPointId_A_Data~",
                table: "ClinicalConflicts");

            migrationBuilder.DropIndex(
                name: "IX_ClinicalConflicts_PatientId_IsAcknowledged_DetectedAt",
                table: "ClinicalConflicts");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_ActorRole_Action_Timestamp",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_EntityId_Timestamp",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Status_CreatedAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "IsDedupPending",
                table: "PatientClinicalDataPoints");

            migrationBuilder.DropColumn(
                name: "AttemptContext",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "IsHighRiskExtraReminder",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "ReminderIntervalHours",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "Symptoms",
                table: "IntakeRecords");

            migrationBuilder.DropColumn(
                name: "IsNewPatient",
                table: "Appointments");

            migrationBuilder.AlterColumn<string>(
                name: "FieldValue",
                table: "PatientClinicalDataPoints",
                type: "text",
                nullable: false,
                comment: "PHI: AES-256 encrypted by application layer before write.",
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "StoragePath",
                table: "ClinicalDocuments",
                type: "text",
                nullable: false,
                comment: "PHI: AES-256 encrypted by application layer before write. Plaintext MUST NOT be inserted.",
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<bool>(
                name: "IsAcknowledged",
                table: "ClinicalConflicts",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "AcknowledgedBy",
                table: "ClinicalConflicts",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "AspNetUsers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "AspNetUsers",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "DateOfBirth",
                table: "AspNetUsers",
                type: "date",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PatientClinicalDataPoints_PatientId",
                table: "PatientClinicalDataPoints",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_PatientId",
                table: "MedicalCodeSuggestions",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalCodeSuggestions_ReviewedBy",
                table: "MedicalCodeSuggestions",
                column: "ReviewedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalConflicts_PatientId",
                table: "ClinicalConflicts",
                column: "PatientId");
        }
    }
}
