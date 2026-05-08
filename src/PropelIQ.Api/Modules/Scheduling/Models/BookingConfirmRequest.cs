using System.ComponentModel.DataAnnotations;
using PropelIQ.Api.Modules.Insurance.Models;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record BookingConfirmRequest : IValidatableObject
{
    [Required]
    public Guid SlotId { get; init; }

    public Guid? PreferredSlotId { get; init; }

    public AppointmentType AppointmentType { get; init; } = AppointmentType.InPerson;

    public InsurancePreCheckRequest Insurance { get; init; } = new();

    [MaxLength(1024)]
    public string? InsurancePreCheckResult { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SlotId == Guid.Empty)
        {
            yield return new ValidationResult("SlotId is required.", [nameof(SlotId)]);
        }

        if (PreferredSlotId.HasValue && PreferredSlotId.Value == Guid.Empty)
        {
            yield return new ValidationResult("PreferredSlotId cannot be empty.", [nameof(PreferredSlotId)]);
        }

        if (PreferredSlotId.HasValue && PreferredSlotId.Value == SlotId)
        {
            yield return new ValidationResult(
                "PreferredSlotId must differ from the selected slot.",
                [nameof(PreferredSlotId)]);
        }
    }
}
