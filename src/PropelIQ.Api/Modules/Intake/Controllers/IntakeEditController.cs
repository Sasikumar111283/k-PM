using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Audit.Models;
using PropelIQ.Api.Modules.Intake.Models;
using PropelIQ.Api.Modules.Intake.Services;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.Intake.Controllers;

/// <summary>
/// Patient self-service intake edit endpoints (EP-005/us_033 task_001).
/// Allows authenticated patients to load, view, and edit previously submitted intake records.
/// Routes: /api/v1/intake-edit/{appointmentId}
/// Auth: Patient role only
/// </summary>
[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/intake-edit/{appointmentId:guid}")]
public sealed class IntakeEditController : ControllerBase
{
    private readonly IIntakeEditService _intakeEditService;
    private readonly IAuditService _auditService;
    private readonly ILogger<IntakeEditController> _logger;

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    public IntakeEditController(
        IIntakeEditService intakeEditService,
        IAuditService auditService,
        ILogger<IntakeEditController> logger)
    {
        _intakeEditService = intakeEditService;
        _auditService = auditService;
        _logger = logger;
    }

    /// <summary>
    /// Load an existing submitted intake record for edit mode (AC-1).
    /// Returns the intake data if it exists, or empty state if no record has been submitted.
    /// This allows the UI to show "Start Intake" instead of edit mode when appropriate.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IntakeEditLoadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LoadIntakeForEdit(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            var loadResponse = await _intakeEditService.LoadIntakeForEditAsync(
                appointmentId, patientId, cancellationToken);

            _logger.LogInformation(
                "Intake edit load: patient {PatientId} loaded intake for appointment {AppointmentId}. " +
                "HasExistingRecord={HasExisting}.",
                patientId, appointmentId, loadResponse.HasExistingRecord);

            return Ok(loadResponse);
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning(
                "Intake edit load: unauthorized access. Patient {PatientId} attempted to load appointment {AppointmentId}.",
                patientId, appointmentId);
            return Forbid();
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Intake edit load: appointment {AppointmentId} not found.", appointmentId);
            return NotFound(new { code = "APPOINTMENT_NOT_FOUND", message = ex.Message });
        }
    }

    /// <summary>
    /// Update an existing submitted intake record with new field values (AC-2, AC-3).
    /// AC-2: Preserves Source and updates LastEditedAt; returns success feedback.
    /// AC-3: Returns field-level validation errors without blocking form.
    /// AC-4: Writes immutable append-only AuditLog entry on success.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<IntakeEditResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateIntake(
        Guid appointmentId,
        [FromBody] IntakeEditRequest request,
        CancellationToken cancellationToken)
    {
        var patientId = GetPatientId();
        if (patientId is null) return Unauthorized();

        try
        {
            // Update the intake record and get audit context
            var (response, auditContext) = await _intakeEditService.UpdateIntakeAsync(
                appointmentId, patientId, request, cancellationToken);

            // AC-4: Log the successful edit to audit log with patient as actor
            if (auditContext is not null)
            {
                var auditContextJson = JsonSerializer.Serialize(
                    auditContext,
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

                var auditRequest = new AuditLogRequest(
                    ActorUserId: patientId,
                    ActorRole: "Patient",
                    Action: AuditAction.Update,
                    EntityType: "IntakeRecord",
                    EntityId: auditContext.IntakeRecordId.ToString(),
                    SourceIPAddress: ClientIp ?? "unknown",
                    AdditionalContext: auditContextJson);

                await _auditService.LogAsync(auditRequest, cancellationToken);

                _logger.LogInformation(
                    "Intake edit audit: logged UPDATE action for IntakeRecord {IntakeId} by patient {PatientId}. " +
                    "SourceIP={ClientIp}.",
                    auditContext.IntakeRecordId, patientId, ClientIp);
            }

            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning(
                "Intake edit save: unauthorized access. Patient {PatientId} attempted to update appointment {AppointmentId}.",
                patientId, appointmentId);
            return Forbid();
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Intake edit save: no submitted record found for appointment {AppointmentId}.", appointmentId);
            return NotFound(new { code = "NO_RECORD_FOUND", message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Intake edit save: unexpected error for appointment {AppointmentId}.", appointmentId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { code = "EDIT_FAILED", message = "An unexpected error occurred while updating intake." });
        }
    }

    /// <summary>
    /// Helper to extract patientId from JWT claims.
    /// Returns null if not found or not authenticated.
    /// </summary>
    private string? GetPatientId()
    {
        var handler = new JwtSecurityTokenHandler();
        var token = HttpContext.Request.Headers["Authorization"]
            .ToString()
            .Replace("Bearer ", "");

        if (string.IsNullOrEmpty(token))
            return null;

        try
        {
            var jwtToken = handler.ReadJwtToken(token);
            return jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
        }
        catch
        {
            return null;
        }
    }
}
