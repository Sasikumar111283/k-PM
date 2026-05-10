using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Infrastructure.Security;
using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Services;
using PropelIQ.Api.Modules.ClinicalIntelligence.Validators;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Controllers;

/// <summary>
/// Exposes ICD-10/CPT code suggestion ingestion, query, and review-action endpoints.
/// Ingestion is restricted to internal sidecar callers (InternalEndpoint policy).
/// Query and review access require Staff or Admin role for the staff code panel.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.PatientResourceAccessPolicyName)]
[Route("api/v1/patients/{patientId}")]
public sealed class ClinicalCodeSuggestionController : ControllerBase
{
    private readonly IMedicalCodeSuggestionIngestionService _ingestionService;
    private readonly ICodeSuggestionQueryService _queryService;
    private readonly IMedicalCodeSuggestionReviewService _reviewService;
    private readonly ILogger<ClinicalCodeSuggestionController> _logger;

    public ClinicalCodeSuggestionController(
        IMedicalCodeSuggestionIngestionService ingestionService,
        ICodeSuggestionQueryService queryService,
        IMedicalCodeSuggestionReviewService reviewService,
        ILogger<ClinicalCodeSuggestionController> logger)
    {
        _ingestionService = ingestionService;
        _queryService = queryService;
        _reviewService = reviewService;
        _logger = logger;
    }

    /// <summary>
    /// Ingest a batch of ICD-10/CPT suggestions from the AI sidecar.
    /// Enforces schema validation, idempotency, and transactional persistence.
    /// Returns ingestion summary including accepted count and manual-coding signal.
    /// </summary>
    [HttpPost("code-suggestions/ingest")]
    [Authorize(Policy = "InternalEndpoint")]
    [ProducesResponseType<MedicalCodeSuggestionIngestionResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Ingest(
        string patientId,
        [FromBody] UpsertMedicalCodeSuggestionRequest request,
        CancellationToken cancellationToken)
    {
        if (!MedicalCodeSuggestionPayloadValidator.TryValidateRequest(
            request,
            Guid.TryParse(patientId, out var parsedId) ? parsedId : Guid.Empty,
            out var containerFailure))
        {
            return BadRequest(new { code = "INVALID_REQUEST", message = containerFailure });
        }

        var result = await _ingestionService.IngestAsync(patientId, request, cancellationToken);

        _logger.LogInformation(
            "Ingest endpoint completed for PatientId={PatientId}. Accepted={Accepted}, Discarded={Discarded}, ManualCodingRequired={Manual}",
            patientId, result.AcceptedCount, result.SchemaInvalidDiscardedCount, result.ManualCodingRequired);

        return Ok(result);
    }

    /// <summary>
    /// Retrieve all code suggestions for a patient with low-confidence annotations.
    /// Returns ManualCodingRequired=true when no suggestions exist.
    /// </summary>
    [HttpGet("code-suggestions")]
    [Authorize(Roles = "Staff,Admin")]
    [ProducesResponseType<MedicalCodeSuggestionQueryResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetForPatient(
        string patientId,
        CancellationToken cancellationToken)
    {
        var result = await _queryService.GetForPatientAsync(patientId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Retrieve code suggestions for a specific source document,
    /// optionally filtered to a single processing run.
    /// </summary>
    [HttpGet("documents/{sourceDocumentId:guid}/code-suggestions")]
    [Authorize(Roles = "Staff,Admin")]
    [ProducesResponseType<MedicalCodeSuggestionQueryResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetByDocument(
        string patientId,
        Guid sourceDocumentId,
        [FromQuery] string? processingRunId,
        CancellationToken cancellationToken)
    {
        var result = await _queryService.GetByDocumentAsync(patientId, sourceDocumentId, processingRunId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// SCR-018 trust-first review panel endpoint.
    /// Returns code suggestion review cards with citation block before action controls,
    /// snippet truncation metadata, and pipeline loading signal for skeleton rendering.
    /// Citation data (source reference, snippet) is always populated, even when the
    /// source document has been deleted (AC-1, AC-2, AC-3, AC-4 / us_043).
    /// </summary>
    [HttpGet("code-suggestions/review-cards")]
    [Authorize(Roles = "Staff,Admin")]
    [ProducesResponseType<CodeSuggestionReviewPanelResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReviewCards(
        string patientId,
        CancellationToken cancellationToken)
    {
        var result = await _queryService.GetReviewCardsAsync(patientId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Returns the full, non-truncated extracted text snippet for a single suggestion.
    /// Used by the "Show more" expand control when the preview is truncated (SnippetHasMore = true).
    /// Returns 404 when the suggestion does not exist for the patient.
    /// </summary>
    [HttpGet("code-suggestions/{suggestionId:guid}/snippet")]
    [Authorize(Roles = "Staff,Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetFullSnippet(
        string patientId,
        Guid suggestionId,
        CancellationToken cancellationToken)
    {
        var snippet = await _queryService.GetFullSnippetAsync(patientId, suggestionId, cancellationToken);
        if (snippet is null)
        {
            return NotFound(new { code = "SUGGESTION_NOT_FOUND", message = "Code suggestion not found for patient." });
        }

        return Ok(new { suggestionId, fullSnippet = snippet });
    }

    /// <summary>
    /// Apply a review action (Accept / Reject / Substitute) to a single code suggestion (us_044).
    ///
    /// Accept:    Sets StaffAction = Accepted, ReviewedBy, ReviewedAt. Idempotent on re-accept.
    /// Reject:    Sets StaffAction = Rejected with optional RejectReason. Code NOT written to verified record.
    /// Substitute: Sets StaffAction = Substituted, StaffSubstituteCode. Original suggestion retained for analysis.
    ///
    /// Emits an immutable AuditLog UPDATE entry for every non-no-op transition (AC-4).
    /// Returns the updated agreement rate in the response (FR-042).
    /// </summary>
    [HttpPatch("code-suggestions/{suggestionId:guid}/review")]
    [Authorize(Roles = "Staff,Admin")]
    [ProducesResponseType<CodeSuggestionReviewResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ReviewSuggestion(
        string patientId,
        Guid suggestionId,
        [FromBody] ReviewMedicalCodeSuggestionRequest request,
        CancellationToken cancellationToken)
    {
        if (!ReviewMedicalCodeSuggestionValidator.TryValidate(request, out var parsedAction, out var failure))
        {
            return BadRequest(new { code = "INVALID_REQUEST", message = failure });
        }

        var actorUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? string.Empty;

        var actorRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
            ?? "Staff";

        var sourceIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var outcome = await _reviewService.ReviewAsync(
            patientId,
            suggestionId,
            parsedAction,
            request.SubstituteCode,
            request.RejectReason,
            actorUserId,
            actorRole,
            sourceIp,
            cancellationToken);

        return outcome.Code switch
        {
            ReviewOutcomeCode.SuggestionNotFound or ReviewOutcomeCode.PatientMismatch =>
                NotFound(new { code = "SUGGESTION_NOT_FOUND", message = "Code suggestion not found for patient." }),
            _ => Ok(outcome.Result)
        };
    }
}

