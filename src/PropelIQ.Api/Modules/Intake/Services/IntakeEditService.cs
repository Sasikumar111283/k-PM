using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Audit.Models;
using PropelIQ.Api.Modules.Intake.Models;

namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// Manages patient self-service intake editing (EP-005/us_033 task_001).
/// Handles loading existing intake records, updating mutable fields while preserving source,
/// and preparing audit context for immutable audit log persistence.
/// 
/// AC-1: Submitted IntakeRecord loads with current values in edit mode.
/// AC-2: Updates persist changed fields, keep Source unchanged, update LastEditedAt, support success feedback.
/// AC-3: Invalid updates return field-level validation errors without destructive value loss.
/// AC-4: Every successful edit prepares audit entry with actor, action, entity, timestamp, source IP.
/// </summary>
public sealed class IntakeEditService : IIntakeEditService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<IntakeEditService> _logger;

    public IntakeEditService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<IntakeEditService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IntakeEditLoadResponse> LoadIntakeForEditAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Verify patient owns this appointment (security check)
        var appointmentExists = await dbContext.Appointments
            .AsNoTracking()
            .AnyAsync(a => a.AppointmentId == appointmentId && a.PatientId == patientId, cancellationToken);

        if (!appointmentExists)
        {
            _logger.LogWarning(
                "Intake edit load: appointment {AppointmentId} not found or patient {PatientId} not owner.",
                appointmentId, patientId);
            throw new UnauthorizedAccessException();
        }

        // Load existing intake record if it exists and is confirmed
        var existingRecord = await dbContext.IntakeRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId && x.IsConfirmedByPatient,
                cancellationToken);

        if (existingRecord is null)
        {
            // No submitted intake yet — return empty state for "Start Intake" UI flow
            _logger.LogInformation(
                "Intake edit load: no existing confirmed record for appointment {AppointmentId}. " +
                "Returning empty state for 'Start Intake' flow.",
                appointmentId);

            return new IntakeEditLoadResponse
            {
                HasExistingRecord = false,
                IntakeId = null,
            };
        }

        // Return existing record with all current values
        _logger.LogInformation(
            "Intake edit load: loaded existing record {IntakeId} for appointment {AppointmentId}. " +
            "Source={Source}, LastEditedAt={LastEditedAt}.",
            existingRecord.IntakeId, appointmentId, existingRecord.Source, existingRecord.LastEditedAt);

        return new IntakeEditLoadResponse
        {
            IntakeId = existingRecord.IntakeId,
            HasExistingRecord = true,
            Vitals = existingRecord.Vitals,
            MedicalHistory = existingRecord.MedicalHistory,
            Medications = existingRecord.Medications,
            Allergies = existingRecord.Allergies,
            SubmittedAt = existingRecord.SubmittedAt,
            LastEditedAt = existingRecord.LastEditedAt,
            Source = existingRecord.Source.ToString(),
        };
    }

    /// <inheritdoc />
    public async Task<(IntakeEditResponse Response, IntakeAuditContext? AuditContext)> UpdateIntakeAsync(
        Guid appointmentId,
        string patientId,
        IntakeEditRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Verify patient owns this appointment (security check)
        var appointmentExists = await dbContext.Appointments
            .AsNoTracking()
            .AnyAsync(a => a.AppointmentId == appointmentId && a.PatientId == patientId, cancellationToken);

        if (!appointmentExists)
        {
            _logger.LogWarning(
                "Intake edit save: appointment {AppointmentId} not found or patient {PatientId} not owner.",
                appointmentId, patientId);
            throw new UnauthorizedAccessException();
        }

        // Load existing confirmed intake record for edit
        var existing = await dbContext.IntakeRecords
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId && x.IsConfirmedByPatient,
                cancellationToken);

        if (existing is null)
        {
            _logger.LogWarning(
                "Intake edit save: no existing confirmed record for appointment {AppointmentId}. " +
                "Cannot edit non-existent record.",
                appointmentId);
            throw new KeyNotFoundException("No submitted intake found to edit.");
        }

        // Track changed fields for audit context
        var changedFields = new Dictionary<string, object>();

        if (existing.Vitals != request.Vitals)
            changedFields["vitals"] = new { old = existing.Vitals, @new = request.Vitals };

        if (existing.MedicalHistory != request.MedicalHistory)
            changedFields["medicalHistory"] = new { old = existing.MedicalHistory, @new = request.MedicalHistory };

        if (existing.Medications != request.Medications)
            changedFields["medications"] = new { old = existing.Medications, @new = request.Medications };

        if (existing.Allergies != request.Allergies)
            changedFields["allergies"] = new { old = existing.Allergies, @new = request.Allergies };

        // Apply updates to mutable fields
        existing.Vitals = request.Vitals;
        existing.MedicalHistory = request.MedicalHistory;
        existing.Medications = request.Medications;
        existing.Allergies = request.Allergies;

        // AC-2: Update LastEditedAt but preserve Source and IsConfirmedByPatient
        var editedAt = DateTime.UtcNow;
        existing.LastEditedAt = editedAt;

        // Persist the update
        await dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Intake edit save: updated record {IntakeId} for appointment {AppointmentId}. " +
            "ChangedFields={ChangeCount}, LastEditedAt={LastEditedAt}.",
            existing.IntakeId, appointmentId, changedFields.Count, existing.LastEditedAt);

        // Prepare audit context for downstream audit logging
        var auditContext = new IntakeAuditContext
        {
            AppointmentId = appointmentId,
            IntakeRecordId = existing.IntakeId,
            OriginalSource = existing.Source.ToString(),
            ChangedFields = changedFields.Count > 0 ? changedFields : null,
            EditedAt = editedAt,
        };

        // Return success response with audit context for controller to log
        var response = new IntakeEditResponse
        {
            IntakeId = existing.IntakeId,
            LastEditedAt = existing.LastEditedAt,
            Message = "Intake updated successfully",
        };

        return (response, auditContext);
    }
}
