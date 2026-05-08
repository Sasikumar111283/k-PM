namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record BookingConfirmResponse(
    bool Success,
    string Code,
    string Message,
    Guid? AppointmentId,
    string? ConfirmationDocumentDownloadPath,
    Guid SlotId,
    Guid? PreferredSlotId,
    string? AppointmentStatus,
    bool PreserveFormState,
    bool ReloadAvailability,
    string? InsurancePreCheckStatus,
    string? InsurancePreCheckDisclaimer);
