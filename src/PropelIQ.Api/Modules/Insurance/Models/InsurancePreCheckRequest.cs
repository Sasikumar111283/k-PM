using System.ComponentModel.DataAnnotations;

namespace PropelIQ.Api.Modules.Insurance.Models;

public sealed record InsurancePreCheckRequest
{
    [MaxLength(256)]
    public string? ProviderName { get; init; }

    [MaxLength(128)]
    public string? MemberId { get; init; }
}