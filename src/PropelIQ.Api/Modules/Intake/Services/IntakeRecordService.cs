using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// Persists patient-confirmed AI intake data into the <c>IntakeRecord</c> table.
/// Enforces the confirmation-first rule: Source=AI and IsConfirmedByPatient=true are only
/// written after the patient explicitly submits their reviewed items (AC-4).
/// </summary>
public sealed class IntakeRecordService : IIntakeRecordService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<IntakeRecordService> _logger;

    public IntakeRecordService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<IntakeRecordService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Guid> PersistAiConfirmedAsync(
        Guid appointmentId,
        IReadOnlyList<string> symptoms,
        IReadOnlyList<string> medications,
        IReadOnlyList<string> allergies,
        IReadOnlyList<string> history,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Idempotency: return existing record without re-inserting (AC-7 retry safety)
        var existing = await dbContext.IntakeRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId && x.IsConfirmedByPatient,
                cancellationToken);

        if (existing is not null)
        {
            _logger.LogInformation(
                "AI intake already confirmed for appointment {AppointmentId}. Returning existing IntakeId={IntakeId}.",
                appointmentId, existing.IntakeId);
            return existing.IntakeId;
        }

        // MedicalHistory JSONB stores both symptoms (acute) and past history (chronic) from AI extraction.
        // Vitals are not collected by conversational AI intake and remain null.
        var medicalHistoryJson = (symptoms.Count > 0 || history.Count > 0)
            ? JsonSerializer.Serialize(new { symptoms, history }, JsonOptions)
            : null;

        var medicationsJson = medications.Count > 0
            ? JsonSerializer.Serialize(medications, JsonOptions)
            : null;

        var allergiesJson = allergies.Count > 0
            ? JsonSerializer.Serialize(allergies, JsonOptions)
            : null;

        var intakeRecord = new IntakeRecord
        {
            AppointmentId = appointmentId,
            Source = IntakeSource.AI,
            IsConfirmedByPatient = true,    // AC-4: only set true on explicit patient submit
            MedicalHistory = medicalHistoryJson,
            Medications = medicationsJson,
            Allergies = allergiesJson,
            Vitals = null,                  // not extracted by conversational AI
            SubmittedAt = DateTime.UtcNow,
            LastEditedAt = DateTime.UtcNow,
        };

        dbContext.IntakeRecords.Add(intakeRecord);
        await dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "IntakeRecord {IntakeId} persisted for appointment {AppointmentId}. " +
            "Source=AI, IsConfirmedByPatient=true, Symptoms={SymptomsCount}, " +
            "Medications={MedicationsCount}, Allergies={AllergiesCount}, History={HistoryCount}.",
            intakeRecord.IntakeId, appointmentId,
            symptoms.Count, medications.Count, allergies.Count, history.Count);

        return intakeRecord.IntakeId;
    }

    /// <inheritdoc />
    public async Task<bool> HasConfirmedIntakeAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.IntakeRecords
            .AsNoTracking()
            .AnyAsync(x => x.AppointmentId == appointmentId && x.IsConfirmedByPatient, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(Guid IntakeId, bool WasUpdate)> PersistManualIntakeAsync(
        Guid appointmentId,
        string? medicalHistory,
        string? medications,
        string? allergies,
        string? symptoms,
        string? vitals,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Check for existing intake record (edit mode)
        var existing = await dbContext.IntakeRecords
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId,
                cancellationToken);

        if (existing is not null)
        {
            // Edit mode: update existing record
            existing.MedicalHistory = medicalHistory;
            existing.Medications = medications;
            existing.Allergies = allergies;
            existing.Symptoms = symptoms;
            existing.Vitals = vitals;
            existing.LastEditedAt = DateTime.UtcNow;
            // Source and IsConfirmedByPatient remain unchanged (should already be Manual and true)

            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Updated existing manual intake record {IntakeId} for appointment {AppointmentId}. " +
                "LastEditedAt updated to {LastEditedAt}.",
                existing.IntakeId, appointmentId, existing.LastEditedAt);

            return (existing.IntakeId, WasUpdate: true);
        }

        // Create mode: new manual intake record
        var intakeRecord = new IntakeRecord
        {
            AppointmentId = appointmentId,
            Source = IntakeSource.Manual,
            IsConfirmedByPatient = true,    // AC-2: manual submit immediately confirms
            MedicalHistory = medicalHistory,
            Medications = medications,
            Allergies = allergies,
            Symptoms = symptoms,
            Vitals = vitals,
            SubmittedAt = DateTime.UtcNow,
            LastEditedAt = DateTime.UtcNow,
        };

        dbContext.IntakeRecords.Add(intakeRecord);
        await dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Created new manual intake record {IntakeId} for appointment {AppointmentId}. " +
            "Source=Manual, IsConfirmedByPatient=true.",
            intakeRecord.IntakeId, appointmentId);

        return (intakeRecord.IntakeId, WasUpdate: false);
    }
}
