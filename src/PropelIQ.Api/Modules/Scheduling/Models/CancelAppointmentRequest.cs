using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record CancelAppointmentRequest : IValidatableObject
{
    public bool ConfirmCancellation { get; init; }

    [MaxLength(280)]
    public string? CancellationReason { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ConfirmCancellation)
        {
            yield return new ValidationResult(
                "Cancellation confirmation is required before the appointment can be cancelled.",
                [nameof(ConfirmCancellation)]);
        }
    }
}