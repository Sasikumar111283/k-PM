using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record MarkAppointmentArrivedRequest
{
    public const int LateArrivalNoteMaxLength = 512;

    [MaxLength(LateArrivalNoteMaxLength)]
    public string? LateArrivalNote { get; init; }
}