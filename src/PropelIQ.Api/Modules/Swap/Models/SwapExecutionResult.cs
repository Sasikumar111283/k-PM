namespace PropelIQ.Api.Modules.Swap.Models;

public sealed record SwapExecutionResult(
    bool Success,
    string Code,
    string Message,
    Guid PreferredSlotId,
    Guid? AppointmentId,
    Guid? PreviousSlotId,
    Guid? CurrentSlotId,
    int AttemptCount);