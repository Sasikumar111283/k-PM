namespace PropelIQ.Api.Modules.Scheduling.Entities;

public class InsuranceRecord
{
    public Guid InsuranceRecordId { get; set; } = Guid.NewGuid();
    public string ProviderName { get; set; } = string.Empty;
    public string MemberId { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}