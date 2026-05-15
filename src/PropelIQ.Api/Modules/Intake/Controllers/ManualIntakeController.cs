using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Intake.Models;
using PropelIQ.Api.Modules.Intake.Services;

namespace PropelIQ.Api.Modules.Intake.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/manual-intake/{appointmentId:guid}")]
public sealed class ManualIntakeController : ControllerBase
{
    private readonly IManualIntakeService _manualIntakeService;
    private readonly ILogger<ManualIntakeController> _logger;

    public ManualIntakeController(
        IManualIntakeService manualIntakeService,
        ILogger<ManualIntakeController> logger)
    {
        _manualIntakeService = manualIntakeService;
        _logger = logger;
    }

    /// <summary>
    /// Load existing intake record for edit mode or initialize empty state.
    /// Returns ManualIntakeLoadResponse with existing data (if present) and AI availability metadata.
    /// Frontend uses availability info to decide between conversational and manual intake modes.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<ManualIntakeLoadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LoadIntake(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var (loadResponse, availability) = await _manualIntakeService.LoadIntakeAsync(
                appointmentId, patientId, cancellationToken);

            // Return combined response with load data and availability
            var combined = new
            {
                data = loadResponse,
                availability = availability
            };

            return Ok(combined);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Load manual intake: appointment {AppointmentId} not found.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Submit manual intake form data.
    /// Creates a new IntakeRecord with Source=Manual and IsConfirmedByPatient=true,
    /// or updates an existing record if one already exists (edit mode).
    /// No AI processing is invoked. Validates all required fields (AC-3).
    /// Returns ManualIntakeResponse with confirmation details.
    /// </summary>
    [HttpPost("submit")]
    [ProducesResponseType<ManualIntakeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SubmitIntake(
        Guid appointmentId,
        [FromBody] ManualIntakeRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Where(entry => entry.Value is not null && entry.Value.Errors.Count > 0)
                .SelectMany(entry => entry.Value!.Errors.Select(error => new ManualIntakeValidationError
                {
                    Code = "VALIDATION_ERROR",
                    Message = error.ErrorMessage,
                    Field = string.IsNullOrWhiteSpace(entry.Key) ? "general" : entry.Key
                }))
                .ToList();

            if (errors.Count == 0)
            {
                errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => new ManualIntakeValidationError
                {
                    Code = "VALIDATION_ERROR",
                    Message = e.ErrorMessage,
                    Field = "general"
                })
                .ToList();
            }

            return UnprocessableEntity(new { errors = errors });
        }

        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var response = await _manualIntakeService.SubmitIntakeAsync(
                appointmentId, patientId, request, cancellationToken);

            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Submit manual intake: appointment {AppointmentId} not found.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning(ex, "Submit manual intake: validation failed for appointment {AppointmentId}.", appointmentId);

            // Parse validation error and return with field information
            var errors = new List<ManualIntakeValidationError>();

            // Map specific field validation errors
            if (ex.Message.Contains("Medical history", StringComparison.OrdinalIgnoreCase))
                errors.Add(new ManualIntakeValidationError
                {
                    Code = "REQUIRED_FIELD",
                    Message = "Medical history is required.",
                    Field = "MedicalHistory"
                });

            if (ex.Message.Contains("Medications", StringComparison.OrdinalIgnoreCase))
                errors.Add(new ManualIntakeValidationError
                {
                    Code = "REQUIRED_FIELD",
                    Message = "Current medications are required.",
                    Field = "Medications"
                });

            if (ex.Message.Contains("Allergies", StringComparison.OrdinalIgnoreCase))
                errors.Add(new ManualIntakeValidationError
                {
                    Code = "REQUIRED_FIELD",
                    Message = "Allergies are required.",
                    Field = "Allergies"
                });

            if (ex.Message.Contains("Symptoms", StringComparison.OrdinalIgnoreCase))
                errors.Add(new ManualIntakeValidationError
                {
                    Code = "REQUIRED_FIELD",
                    Message = "Current symptoms are required.",
                    Field = "Symptoms"
                });

            // If no specific field matched, return generic validation error
            if (errors.Count == 0)
                errors.Add(new ManualIntakeValidationError
                {
                    Code = "VALIDATION_ERROR",
                    Message = ex.Message,
                    Field = "general"
                });

            return UnprocessableEntity(new { errors = errors });
        }
    }

    /// <summary>
    /// Get AI availability status for the appointment.
    /// Frontend uses this to decide between conversational and manual intake modes.
    /// Returns immediately without waiting for any health checks.
    /// </summary>
    [HttpGet("availability")]
    [ProducesResponseType<ManualIntakeAvailabilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAvailability(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        var availability = await _manualIntakeService.GetAvailabilityAsync(appointmentId, cancellationToken);
        return Ok(availability);
    }

    /// <summary>
    /// Helper to extract patientId from JWT claims.
    /// Returns null if not found or not authenticated.
    /// </summary>
    private string? GetPatientId()
    {
        return User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
