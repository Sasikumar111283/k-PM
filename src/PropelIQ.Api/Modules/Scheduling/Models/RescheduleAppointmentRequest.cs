using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record RescheduleAppointmentRequest : IValidatableObject
{
    [Required]
    public Guid NewSlotId { get; init; }

    public Guid? PreferredSlotId { get; init; }

    public bool ConfirmReschedule { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (NewSlotId == Guid.Empty)
        {
            yield return new ValidationResult("NewSlotId is required.", [nameof(NewSlotId)]);
        }

        if (PreferredSlotId.HasValue && PreferredSlotId.Value == Guid.Empty)
        {
            yield return new ValidationResult("PreferredSlotId cannot be empty.", [nameof(PreferredSlotId)]);
        }

        if (PreferredSlotId.HasValue && PreferredSlotId.Value == NewSlotId)
        {
            yield return new ValidationResult(
                "PreferredSlotId must differ from NewSlotId.",
                [nameof(PreferredSlotId)]);
        }

        if (!ConfirmReschedule)
        {
            yield return new ValidationResult(
                "Reschedule confirmation is required before changes can be applied.",
                [nameof(ConfirmReschedule)]);
        }
    }
}