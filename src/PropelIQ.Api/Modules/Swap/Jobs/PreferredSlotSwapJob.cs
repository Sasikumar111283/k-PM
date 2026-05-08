using PropelIQ.Api.Modules.Swap.Services;

namespace PropelIQ.Api.Modules.Swap.Jobs;

public interface IPreferredSlotSwapJob
{
    Task ExecuteAsync(Guid preferredSlotId, CancellationToken cancellationToken = default);
}

public sealed class PreferredSlotSwapJob : IPreferredSlotSwapJob
{
    private readonly IPreferredSlotSwapService _preferredSlotSwapService;
    private readonly ILogger<PreferredSlotSwapJob> _logger;

    public PreferredSlotSwapJob(
        IPreferredSlotSwapService preferredSlotSwapService,
        ILogger<PreferredSlotSwapJob> logger)
    {
        _preferredSlotSwapService = preferredSlotSwapService;
        _logger = logger;
    }

    public async Task ExecuteAsync(Guid preferredSlotId, CancellationToken cancellationToken = default)
    {
        var result = await _preferredSlotSwapService.ExecuteAsync(preferredSlotId, cancellationToken);

        _logger.LogInformation(
            "Preferred-slot swap job processed slot {PreferredSlotId}. Success {Success}. Code {Code}. Appointment {AppointmentId}. Attempt {AttemptCount}.",
            preferredSlotId,
            result.Success,
            result.Code,
            result.AppointmentId,
            result.AttemptCount);
    }
}