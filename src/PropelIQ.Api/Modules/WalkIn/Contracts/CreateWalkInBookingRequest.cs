using System.ComponentModel.DataAnnotations;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.WalkIn.Contracts;

public enum WalkInPatientLinkMode
{
    CreateNew = 0,
    LinkExisting = 1,
}

public sealed record WalkInAccountCreateRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(128)]
    public string Password { get; init; } = string.Empty;

    [MaxLength(128)]
    public string? FirstName { get; init; }

    [MaxLength(128)]
    public string? LastName { get; init; }

    public DateOnly? DateOfBirth { get; init; }
}

public sealed record CreateWalkInBookingRequest : IValidatableObject
{
    [Required]
    [MaxLength(256)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string PhoneNumber { get; init; } = string.Empty;

    public Guid? SlotId { get; init; }

    public bool QueueOnly { get; init; }

    public AppointmentType AppointmentType { get; init; } = AppointmentType.InPerson;

    public WalkInPatientLinkMode LinkMode { get; init; } = WalkInPatientLinkMode.CreateNew;

    [MaxLength(450)]
    public string? ExistingPatientId { get; init; }

    public bool CreatePatientAccount { get; init; }

    public WalkInAccountCreateRequest? Account { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(FullName))
        {
            yield return new ValidationResult("FullName is required.", [nameof(FullName)]);
        }

        if (string.IsNullOrWhiteSpace(PhoneNumber))
        {
            yield return new ValidationResult("PhoneNumber is required.", [nameof(PhoneNumber)]);
        }

        if (SlotId.HasValue && SlotId.Value == Guid.Empty)
        {
            yield return new ValidationResult("SlotId cannot be an empty GUID.", [nameof(SlotId)]);
        }

        if (LinkMode == WalkInPatientLinkMode.LinkExisting && string.IsNullOrWhiteSpace(ExistingPatientId))
        {
            yield return new ValidationResult(
                "ExistingPatientId is required when LinkMode is LinkExisting.",
                [nameof(ExistingPatientId), nameof(LinkMode)]);
        }

        if (LinkMode == WalkInPatientLinkMode.CreateNew && !string.IsNullOrWhiteSpace(ExistingPatientId))
        {
            yield return new ValidationResult(
                "ExistingPatientId must not be set when LinkMode is CreateNew.",
                [nameof(ExistingPatientId), nameof(LinkMode)]);
        }

        if (LinkMode == WalkInPatientLinkMode.LinkExisting && CreatePatientAccount)
        {
            yield return new ValidationResult(
                "CreatePatientAccount cannot be true when linking to an existing patient.",
                [nameof(CreatePatientAccount), nameof(LinkMode)]);
        }

        if (CreatePatientAccount && Account is null)
        {
            yield return new ValidationResult(
                "Account details are required when CreatePatientAccount is enabled.",
                [nameof(Account), nameof(CreatePatientAccount)]);
        }
    }
}
