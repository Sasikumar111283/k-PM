using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.AiResilience.Services;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;
using PropelIQ.Api.Modules.Intake.Models;

namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// Implements manual intake form persistence and edit-mode handling.
/// Enforces create-or-update semantics to prevent duplicate IntakeRecords per appointment (AC-3).
/// Always persists with Source=Manual and IsConfirmedByPatient=true (AC-2).
/// Remains fully operable when AI pipeline is unavailable (AC-4).
/// </summary>
public sealed class ManualIntakeService : IManualIntakeService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly IIntakeRecordService _intakeRecordService;
    private readonly IAiCircuitBreakerService _circuitBreakerService;
    private readonly ILogger<ManualIntakeService> _logger;

    public ManualIntakeService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        IIntakeRecordService intakeRecordService,
        IAiCircuitBreakerService circuitBreakerService,
        ILogger<ManualIntakeService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _intakeRecordService = intakeRecordService;
        _circuitBreakerService = circuitBreakerService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<(ManualIntakeLoadResponse? LoadResponse, ManualIntakeAvailabilityDto Availability)> LoadIntakeAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Try to load existing intake record for edit mode
        var existing = await dbContext.IntakeRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId,
                cancellationToken);

        ManualIntakeLoadResponse? loadResponse = null;
        if (existing is not null)
        {
            loadResponse = new ManualIntakeLoadResponse
            {
                IntakeId = existing.IntakeId,
                MedicalHistory = DeserializeField(existing.MedicalHistory),
                Medications = DeserializeField(existing.Medications),
                Allergies = DeserializeField(existing.Allergies),
                Symptoms = DeserializeField(existing.Symptoms),
                Vitals = DeserializeField(existing.Vitals),
                SubmittedAt = existing.SubmittedAt,
                LastEditedAt = existing.LastEditedAt,
                IsConfirmedByPatient = existing.IsConfirmedByPatient,
            };

            _logger.LogInformation(
                "Loaded existing intake record {IntakeId} for appointment {AppointmentId} in edit mode.",
                existing.IntakeId, appointmentId);
        }

        var isAiAvailable = !await _circuitBreakerService.IsCircuitOpenAsync(cancellationToken);

        var availability = new ManualIntakeAvailabilityDto
        {
            IsAiAvailable = isAiAvailable,
            ActiveMode = isAiAvailable ? "conversational" : "manual",
            Message = isAiAvailable
                ? null
                : "AI intake is temporarily unavailable. You can continue in manual mode.",
            FallbackCta = "Use Manual Form",
        };

        return (loadResponse, availability);
    }

    /// <inheritdoc />
    public async Task<ManualIntakeResponse> SubmitIntakeAsync(
        Guid appointmentId,
        string patientId,
        ManualIntakeRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validate ownership
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        // Validate request fields
        ValidateRequest(request);

        // Persist via IntakeRecordService (handles create-or-update semantics)
        var (intakeId, wasUpdate) = await _intakeRecordService.PersistManualIntakeAsync(
            appointmentId,
            SerializeField(request.MedicalHistory),
            SerializeField(request.Medications),
            SerializeField(request.Allergies),
            SerializeField(request.Symptoms),
            SerializeField(request.Vitals),
            cancellationToken);

        // Get submitted timestamps
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var record = await dbContext.IntakeRecords
            .AsNoTracking()
            .FirstAsync(x => x.IntakeId == intakeId, cancellationToken);

        _logger.LogInformation(
            wasUpdate
                ? "Updated manual intake record {IntakeId} for appointment {AppointmentId}."
                : "Created new manual intake record {IntakeId} for appointment {AppointmentId}.",
            intakeId, appointmentId);

        return new ManualIntakeResponse
        {
            IntakeId = intakeId,
            Source = "Manual",
            IsConfirmedByPatient = true,
            SubmittedAt = record.SubmittedAt,
            LastEditedAt = record.LastEditedAt,
            IsEditMode = wasUpdate,
        };
    }

    /// <inheritdoc />
    public async Task<ManualIntakeAvailabilityDto> GetAvailabilityAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var isAiAvailable = !await _circuitBreakerService.IsCircuitOpenAsync(cancellationToken);

        return new ManualIntakeAvailabilityDto
        {
            IsAiAvailable = isAiAvailable,
            ActiveMode = isAiAvailable ? "conversational" : "manual",
            Message = isAiAvailable
                ? null
                : "AI intake is temporarily unavailable. You can continue in manual mode.",
            FallbackCta = "Use Manual Form",
        };
    }

    /// <inheritdoc />
    public async Task<IntakeModeSnapshotDto> ExportManualSnapshotAsync(
        Guid appointmentId,
        string patientId,
        ManualCarryoverRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var medicalHistory = NormalizeText(request.MedicalHistory);
        var medications = NormalizeText(request.Medications);
        var allergies = NormalizeText(request.Allergies);
        var symptoms = NormalizeText(request.Symptoms);
        var vitals = NormalizeText(request.Vitals);

        return new IntakeModeSnapshotDto
        {
            AppointmentId = appointmentId,
            ActiveMode = "manual",
            LastUpdatedAtUtc = DateTime.UtcNow,
            MedicalHistory = medicalHistory,
            Medications = medications,
            Allergies = allergies,
            Symptoms = symptoms,
            Vitals = vitals,
            HistoryItems = ToItems(medicalHistory),
            MedicationItems = ToItems(medications),
            AllergyItems = ToItems(allergies),
            SymptomItems = ToItems(symptoms),
        };
    }

    /// <summary>
    /// Validate that the request has all required fields with proper length.
    /// Throws ValidationException on failure.
    /// </summary>
    private static void ValidateRequest(ManualIntakeRequest request)
    {
        var errors = new List<ValidationResult>();
        var context = new ValidationContext(request);

        if (!Validator.TryValidateObject(request, context, errors, validateAllProperties: true))
        {
            var errorMessages = string.Join("; ", errors.Select(e => e.ErrorMessage));
            throw new ValidationException($"Manual intake validation failed: {errorMessages}");
        }
    }

    /// <summary>
    /// Serialize a string field to JSON if it contains content, otherwise return null.
    /// Wraps text in a simple structure for consistency with AI extraction (which uses nested JSON).
    /// </summary>
    private static string? SerializeField(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        // Store as plain string JSON (will be stored in JSONB column)
        return JsonSerializer.Serialize(value, JsonOptions);
    }

    /// <summary>
    /// Deserialize a JSON field back to its string representation.
    /// Handles both old format (plain string JSON) and potential future formats.
    /// </summary>
    private static string? DeserializeField(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            // Try to deserialize as JSON string
            return JsonSerializer.Deserialize<string>(json, JsonOptions) ?? null;
        }
        catch
        {
            // If deserialization fails, return as-is (defensive)
            return json;
        }
    }

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = string.Join(
            Environment.NewLine,
            value
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x)));

        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static List<string> ToItems(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Validate that the patient owns the appointment (ownership check).
    /// </summary>
    private async Task ValidateOwnershipAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Appointment {appointmentId} not found.");

        // Verify patient ownership
        if (appointment.PatientId != patientId)
            throw new UnauthorizedAccessException($"Patient {patientId} does not own appointment {appointmentId}.");
    }
}
