using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Queue.Contracts;

public enum QueueMoveDirection
{
    Up = 0,
    Down = 1,
}

public sealed record ReorderQueueItemRequest : IValidatableObject
{
    public QueueMoveDirection Direction { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Direction))
        {
            yield return new ValidationResult(
                "Direction must be either Up (0) or Down (1).",
                [nameof(Direction)]);
        }
    }
}

public sealed record RemoveQueueItemRequest : IValidatableObject
{
    public const string RequiredConfirmationToken = "CONFIRM_REMOVE";

    public bool ConfirmRemoval { get; init; }

    [MaxLength(64)]
    public string ConfirmationToken { get; init; } = string.Empty;

    [MaxLength(64)]
    public string? ReasonCode { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ConfirmRemoval)
        {
            yield return new ValidationResult(
                "ConfirmRemoval must be true to proceed.",
                [nameof(ConfirmRemoval)]);
        }

        if (!string.Equals(ConfirmationToken, RequiredConfirmationToken, StringComparison.Ordinal))
        {
            yield return new ValidationResult(
                $"ConfirmationToken must equal {RequiredConfirmationToken}.",
                [nameof(ConfirmationToken)]);
        }
    }
}

public sealed record SameDayQueueItemResponse(
    Guid QueueEntryId,
    Guid AppointmentId,
    string PatientId,
    string PatientName,
    string AppointmentType,
    int QueuePosition,
    DateTime CreatedAtUtc);

public sealed record QueueReorderResponse(
    bool Success,
    string Code,
    string Message,
    Guid QueueEntryId,
    int PreviousPosition,
    int CurrentPosition,
    bool NoOp);

public sealed record QueueRemovalResponse(
    bool Success,
    string Code,
    string Message,
    Guid QueueEntryId,
    int RemovedPosition,
    bool NoOp);