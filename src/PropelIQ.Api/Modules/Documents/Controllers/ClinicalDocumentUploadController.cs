using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.Documents.Models;
using PropelIQ.Api.Modules.Documents.Services;

namespace PropelIQ.Api.Modules.Documents.Controllers;

[ApiController]
[Authorize(Roles = "Patient,Staff")]
[Authorize(Policy = AuthorizationPolicies.PatientResourceAccessPolicyName)]
[Route("api/v1/patients/{patientId}/documents")]
public sealed class ClinicalDocumentUploadController : ControllerBase
{
    private readonly IClinicalDocumentUploadService _clinicalDocumentUploadService;

    public ClinicalDocumentUploadController(IClinicalDocumentUploadService clinicalDocumentUploadService)
    {
        _clinicalDocumentUploadService = clinicalDocumentUploadService;
    }

    private string? CurrentUserId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "Patient";

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(IClinicalDocumentUploadService.MaxMultipartBodyLengthBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = IClinicalDocumentUploadService.MaxMultipartBodyLengthBytes)]
    [ProducesResponseType<ClinicalDocumentUploadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UploadDocuments(
        string patientId,
        [FromForm] ClinicalDocumentUploadRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Unauthorized();
        }

        if (request.Files.Count == 0)
        {
            return BadRequest(new
            {
                code = "FILES_REQUIRED",
                message = "At least one file is required for upload.",
            });
        }

        if (CurrentRole.Equals("Patient", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(CurrentUserId, patientId, StringComparison.Ordinal))
        {
            return Forbid();
        }

        var response = await _clinicalDocumentUploadService.UploadAsync(
            patientId,
            CurrentUserId,
            CurrentRole,
            ClientIp,
            request.Files,
            cancellationToken);

        return Ok(response);
    }
}
