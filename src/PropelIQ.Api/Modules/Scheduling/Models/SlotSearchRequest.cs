using System.ComponentModel.DataAnnotations;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record SlotSearchRequest : IValidatableObject
{
    public DateOnly FromDate { get; init; }
    public DateOnly ToDate { get; init; }
    public AppointmentType? AppointmentType { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FromDate == default)
        {
            yield return new ValidationResult("FromDate is required.", [nameof(FromDate)]);
        }

        if (ToDate == default)
        {
            yield return new ValidationResult("ToDate is required.", [nameof(ToDate)]);
        }

        if (FromDate == default || ToDate == default)
        {
            yield break;
        }

        if (ToDate < FromDate)
        {
            yield return new ValidationResult("ToDate must be on or after FromDate.", [nameof(ToDate)]);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        if (FromDate < today)
        {
            yield return new ValidationResult("FromDate cannot be in the past.", [nameof(FromDate)]);
        }

        if (ToDate.DayNumber - FromDate.DayNumber > 90)
        {
            yield return new ValidationResult("Date range cannot exceed 90 days.", [nameof(ToDate)]);
        }

        var ninetyDaysAhead = today.AddDays(90);
        if (ToDate > ninetyDaysAhead)
        {
            yield return new ValidationResult("ToDate must be within the next 90 days.", [nameof(ToDate)]);
        }
    }
}
