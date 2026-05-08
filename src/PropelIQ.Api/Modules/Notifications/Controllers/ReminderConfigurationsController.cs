using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PropelIQ.Api.Modules.Notifications.Models;
using PropelIQ.Api.Modules.Notifications.Services;

namespace PropelIQ.Api.Modules.Notifications.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/v1/reminder-configurations")]
public sealed class ReminderConfigurationsController : ControllerBase
{
    private readonly IReminderConfigurationService _reminderConfigurationService;

    public ReminderConfigurationsController(IReminderConfigurationService reminderConfigurationService)
    {
        _reminderConfigurationService = reminderConfigurationService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ReminderConfigurationGroupResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var grouped = await _reminderConfigurationService.GetGroupedAsync(cancellationToken);
        return Ok(grouped);
    }

    [HttpGet("tokens")]
    [ProducesResponseType<IReadOnlyList<ReminderTokenDefinition>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> TokenCatalog(CancellationToken cancellationToken)
    {
        var tokens = await _reminderConfigurationService.GetTokenCatalogAsync(cancellationToken);
        return Ok(tokens);
    }

    [HttpPost]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] ReminderConfigurationCreateRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "REMINDER_CONFIGURATION_VALIDATION_FAILED",
                message = "Please review reminder configuration values and try again.",
                errors = ModelState,
            });
        }

        var result = await _reminderConfigurationService.CreateAsync(request, cancellationToken);
        return result.Status switch
        {
            ReminderConfigurationMutationStatus.Success => StatusCode(StatusCodes.Status201Created, ToMutationResponse(result)),
            ReminderConfigurationMutationStatus.Conflict => Conflict(ToMutationResponse(result)),
            ReminderConfigurationMutationStatus.ValidationFailed => UnprocessableEntity(ToMutationResponse(result)),
            _ => StatusCode(StatusCodes.Status500InternalServerError, ToMutationResponse(result)),
        };
    }

    [HttpPut("{configId:guid}")]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(
        Guid configId,
        [FromBody] ReminderConfigurationUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return UnprocessableEntity(new
            {
                code = "REMINDER_CONFIGURATION_VALIDATION_FAILED",
                message = "Please review reminder configuration values and try again.",
                errors = ModelState,
            });
        }

        var result = await _reminderConfigurationService.UpdateAsync(configId, request, cancellationToken);
        return result.Status switch
        {
            ReminderConfigurationMutationStatus.Success => Ok(ToMutationResponse(result)),
            ReminderConfigurationMutationStatus.NotFound => NotFound(ToMutationResponse(result)),
            ReminderConfigurationMutationStatus.Conflict => Conflict(ToMutationResponse(result)),
            ReminderConfigurationMutationStatus.ValidationFailed => UnprocessableEntity(ToMutationResponse(result)),
            _ => StatusCode(StatusCodes.Status500InternalServerError, ToMutationResponse(result)),
        };
    }

    [HttpDelete("{configId:guid}")]
    [ProducesResponseType<ReminderConfigurationDeleteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ReminderConfigurationMutationResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Delete(Guid configId, CancellationToken cancellationToken)
    {
        var result = await _reminderConfigurationService.DeleteAsync(configId, cancellationToken);

        if (result.Status == ReminderConfigurationMutationStatus.NotFound)
        {
            return NotFound(ToMutationResponse(result));
        }

        if (result.AppointmentType is null)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, ToMutationResponse(result));
        }

        return Ok(new ReminderConfigurationDeleteResponse(
            Code: result.Code,
            Message: result.Message,
            AppointmentType: result.AppointmentType.Value,
            UsingSystemFallback: result.UsingSystemFallback));
    }

    private static ReminderConfigurationMutationResponse ToMutationResponse(ReminderConfigurationMutationResult result)
        => new(
            Code: result.Code,
            Message: result.Message,
            Configuration: result.Configuration,
            UsingSystemFallback: result.UsingSystemFallback);
}
