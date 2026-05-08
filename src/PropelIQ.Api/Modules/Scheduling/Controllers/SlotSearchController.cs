using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Scheduling.Models;
using PropelIQ.Api.Modules.Scheduling.Services;

namespace PropelIQ.Api.Modules.Scheduling.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/v1/slots")]
public sealed class SlotSearchController : ControllerBase
{
    private readonly ISlotAvailabilityCacheService _slotAvailabilityCacheService;

    public SlotSearchController(ISlotAvailabilityCacheService slotAvailabilityCacheService)
    {
        _slotAvailabilityCacheService = slotAvailabilityCacheService;
    }

    [HttpGet]
    [ProducesResponseType<SlotSearchResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<IActionResult> SearchViaQuery(
        [FromQuery] SlotSearchRequest request,
        CancellationToken cancellationToken)
    {
        return SearchInternalAsync(request, cancellationToken);
    }

    [HttpPost("search")]
    [ProducesResponseType<SlotSearchResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<IActionResult> SearchViaBody(
        [FromBody] SlotSearchRequest request,
        CancellationToken cancellationToken)
    {
        return SearchInternalAsync(request, cancellationToken);
    }

    private async Task<IActionResult> SearchInternalAsync(
        SlotSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "SLOT_SEARCH_VALIDATION_FAILED",
                message = "Please provide a valid slot search range (maximum 90 days).",
                errors = ModelState,
            });
        }

        var response = await _slotAvailabilityCacheService.GetOrLoadAsync(request, cancellationToken);
        return Ok(response);
    }
}
