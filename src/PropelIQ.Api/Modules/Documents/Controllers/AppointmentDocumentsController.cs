using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Documents.Services;

namespace PropelIQ.Api.Modules.Documents.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/patient/appointments/{appointmentId:guid}/documents")]
public sealed class AppointmentDocumentsController : ControllerBase
{
    private readonly IAppointmentPdfService _appointmentPdfService;

    public AppointmentDocumentsController(IAppointmentPdfService appointmentPdfService)
    {
        _appointmentPdfService = appointmentPdfService;
    }

    [HttpGet("confirmation-pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadConfirmationPdf(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var patientId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(patientId))
        {
            return Unauthorized();
        }

        var document = await _appointmentPdfService.GetOrGenerateForPatientAsync(
            appointmentId,
            patientId,
            cancellationToken);

        if (document is null)
        {
            return NotFound(new
            {
                code = "CONFIRMATION_DOCUMENT_NOT_FOUND",
                message = "Confirmation PDF is not available yet. Please try again shortly.",
            });
        }

        return File(
            document.DocumentBytes,
            document.ContentType,
            document.FileName,
            enableRangeProcessing: true);
    }
}
