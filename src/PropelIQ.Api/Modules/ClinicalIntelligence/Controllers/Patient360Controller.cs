using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.ClinicalIntelligence.Models;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Controllers;

[ApiController]
[Authorize(Roles = "Staff,Admin")]
[Route("api/v1/staff/patients/{patientId}/clinical-profile")]
public sealed class Patient360Controller : ControllerBase
{
    private readonly IPatient360ProjectionService _projectionService;

    public Patient360Controller(IPatient360ProjectionService projectionService)
    {
        _projectionService = projectionService;
    }

    [HttpGet]
    [ProducesResponseType<Patient360TabbedDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByPatientId(
        string patientId,
        CancellationToken cancellationToken)
    {
        var payload = await _projectionService.BuildAsync(patientId, cancellationToken);
        return Ok(payload);
    }
}