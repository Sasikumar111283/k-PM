namespace PropelIQ.Api.Modules.Risk.Configuration;

public sealed class NoShowRiskRuleConfig
{
    public decimal DefaultLowRiskScore { get; set; }

    public decimal NewPatientDefaultScore { get; set; }

    public NoShowRiskWeights Weights { get; set; } = new();

    public NoShowRiskThresholds Thresholds { get; set; } = new();

    public NoShowRiskRuleBounds Rules { get; set; } = new();
}

public sealed class NoShowRiskWeights
{
    public decimal PriorNoShowCount { get; set; }

    public decimal LeadTime { get; set; }

    public decimal InsuranceStatus { get; set; }

    public decimal IntakeCompletion { get; set; }
}

public sealed class NoShowRiskThresholds
{
    public decimal MediumMin { get; set; }

    public decimal HighMin { get; set; }
}

public sealed class NoShowRiskRuleBounds
{
    public int PriorNoShowCountMedium { get; set; }

    public int PriorNoShowCountHigh { get; set; }

    public int LeadTimeHoursMedium { get; set; }

    public int LeadTimeHoursHigh { get; set; }
}
