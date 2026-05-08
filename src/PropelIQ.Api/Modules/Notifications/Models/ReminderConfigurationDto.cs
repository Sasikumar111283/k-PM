using System.ComponentModel.DataAnnotations;
using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Notifications.Models;

public sealed record ReminderConfigurationItemResponse(
    Guid ConfigId,
    AppointmentType AppointmentType,
    int ReminderIntervalHours,
    NotificationChannel Channel,
    string MessageTemplate,
    bool IsActive);

public sealed record ReminderConfigurationFallbackResponse(
    int ReminderIntervalHours,
    NotificationChannel Channel,
    string Source);

public sealed record ReminderConfigurationGroupResponse(
    AppointmentType AppointmentType,
    bool UsingSystemFallback,
    IReadOnlyList<ReminderConfigurationItemResponse> Configurations,
    IReadOnlyList<ReminderConfigurationFallbackResponse> EffectiveFallbacks);

public sealed record ReminderConfigurationMutationResponse(
    string Code,
    string Message,
    ReminderConfigurationItemResponse? Configuration,
    bool UsingSystemFallback);

public sealed record ReminderConfigurationDeleteResponse(
    string Code,
    string Message,
    AppointmentType AppointmentType,
    bool UsingSystemFallback);

public sealed record ReminderConfigurationCreateRequest
{
    [Required]
    public AppointmentType AppointmentType { get; init; }

    [Range(1, 720)]
    public int ReminderIntervalHours { get; init; }

    [Required]
    public NotificationChannel Channel { get; init; }

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string MessageTemplate { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}

public sealed record ReminderConfigurationUpdateRequest
{
    [Range(1, 720)]
    public int ReminderIntervalHours { get; init; }

    [Required]
    public NotificationChannel Channel { get; init; }

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string MessageTemplate { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}

public enum ReminderConfigurationMutationStatus
{
    Success = 0,
    NotFound = 1,
    Conflict = 2,
    ValidationFailed = 3,
}

public sealed record ReminderConfigurationMutationResult(
    ReminderConfigurationMutationStatus Status,
    string Code,
    string Message,
    ReminderConfigurationItemResponse? Configuration,
    AppointmentType? AppointmentType,
    bool UsingSystemFallback);
