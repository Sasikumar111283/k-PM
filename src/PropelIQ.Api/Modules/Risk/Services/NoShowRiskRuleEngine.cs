using Microsoft.Extensions.Options;
using PropelIQ.Api.Modules.Risk.Configuration;
using PropelIQ.Api.Modules.Risk.Models;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Risk.Services;

public interface INoShowRiskRuleEngine
{
    NoShowRiskComputationResult Compute(NoShowRiskRuleInput input);
}

public sealed class NoShowRiskRuleEngine : INoShowRiskRuleEngine
{
    private const decimal FallbackLowScore = 0.20m;
    private const decimal FallbackNewPatientScore = 0.55m;

    private readonly NoShowRiskRuleConfig _config;
    private readonly ILogger<NoShowRiskRuleEngine> _logger;

    public NoShowRiskRuleEngine(
        IOptions<NoShowRiskRuleConfig> options,
        ILogger<NoShowRiskRuleEngine> logger)
    {
        _config = options.Value;
        _logger = logger;
    }

    public NoShowRiskComputationResult Compute(NoShowRiskRuleInput input)
    {
        var validationErrors = ValidateConfiguration();
        if (validationErrors.Count > 0)
        {
            _logger.LogWarning(
                "No-show risk configuration is incomplete. Missing or invalid keys: {Keys}. Applying safe Low fallback.",
                string.Join(", ", validationErrors));

            var fallbackScore = Clamp01(_config.DefaultLowRiskScore > 0 ? _config.DefaultLowRiskScore : FallbackLowScore);
            return new NoShowRiskComputationResult(
                Score: fallbackScore,
                Level: NoShowRiskLevel.Low,
                IsNewPatientIndicator: false,
                UsedFallback: true,
                ReasonCode: "RISK_CONFIG_FALLBACK");
        }

        if (input.IsNewPatient)
        {
            var newPatientScore = Clamp01(
                _config.NewPatientDefaultScore > 0 ? _config.NewPatientDefaultScore : FallbackNewPatientScore);

            return new NoShowRiskComputationResult(
                Score: newPatientScore,
                Level: NoShowRiskLevel.Medium,
                IsNewPatientIndicator: true,
                UsedFallback: false,
                ReasonCode: "NEW_PATIENT_DEFAULT");
        }

        var priorNoShowFactor = ResolvePriorNoShowFactor(input.PriorNoShowCount);
        var leadTimeFactor = ResolveLeadTimeFactor(input.LeadTimeHours);
        var insuranceFactor = ResolveInsuranceFactor(input.InsurancePreCheckStatus);
        var intakeFactor = input.IsIntakeCompleted ? 0.00m : 1.00m;

        var weights = _config.Weights;
        var weightedTotal =
            (priorNoShowFactor * weights.PriorNoShowCount) +
            (leadTimeFactor * weights.LeadTime) +
            (insuranceFactor * weights.InsuranceStatus) +
            (intakeFactor * weights.IntakeCompletion);

        var weightTotal =
            weights.PriorNoShowCount +
            weights.LeadTime +
            weights.InsuranceStatus +
            weights.IntakeCompletion;

        var score = weightTotal > 0 ? Clamp01(weightedTotal / weightTotal) : FallbackLowScore;

        var level = score >= _config.Thresholds.HighMin
            ? NoShowRiskLevel.High
            : score >= _config.Thresholds.MediumMin
                ? NoShowRiskLevel.Medium
                : NoShowRiskLevel.Low;

        return new NoShowRiskComputationResult(
            Score: score,
            Level: level,
            IsNewPatientIndicator: false,
            UsedFallback: false,
            ReasonCode: "RULES_APPLIED");
    }

    private List<string> ValidateConfiguration()
    {
        var missing = new List<string>();

        if (_config.Weights.PriorNoShowCount <= 0)
        {
            missing.Add("NoShowRisk:Weights:PriorNoShowCount");
        }

        if (_config.Weights.LeadTime <= 0)
        {
            missing.Add("NoShowRisk:Weights:LeadTime");
        }

        if (_config.Weights.InsuranceStatus <= 0)
        {
            missing.Add("NoShowRisk:Weights:InsuranceStatus");
        }

        if (_config.Weights.IntakeCompletion <= 0)
        {
            missing.Add("NoShowRisk:Weights:IntakeCompletion");
        }

        if (_config.Thresholds.MediumMin <= 0 || _config.Thresholds.MediumMin >= 1)
        {
            missing.Add("NoShowRisk:Thresholds:MediumMin");
        }

        if (_config.Thresholds.HighMin <= _config.Thresholds.MediumMin || _config.Thresholds.HighMin > 1)
        {
            missing.Add("NoShowRisk:Thresholds:HighMin");
        }

        if (_config.Rules.PriorNoShowCountMedium < 0)
        {
            missing.Add("NoShowRisk:Rules:PriorNoShowCountMedium");
        }

        if (_config.Rules.PriorNoShowCountHigh <= _config.Rules.PriorNoShowCountMedium)
        {
            missing.Add("NoShowRisk:Rules:PriorNoShowCountHigh");
        }

        if (_config.Rules.LeadTimeHoursHigh <= 0)
        {
            missing.Add("NoShowRisk:Rules:LeadTimeHoursHigh");
        }

        if (_config.Rules.LeadTimeHoursMedium <= _config.Rules.LeadTimeHoursHigh)
        {
            missing.Add("NoShowRisk:Rules:LeadTimeHoursMedium");
        }

        return missing;
    }

    private decimal ResolvePriorNoShowFactor(int count)
    {
        if (count >= _config.Rules.PriorNoShowCountHigh)
        {
            return 1.00m;
        }

        if (count >= _config.Rules.PriorNoShowCountMedium)
        {
            return 0.60m;
        }

        return 0.00m;
    }

    private decimal ResolveLeadTimeFactor(double leadTimeHours)
    {
        if (leadTimeHours <= _config.Rules.LeadTimeHoursHigh)
        {
            return 1.00m;
        }

        if (leadTimeHours <= _config.Rules.LeadTimeHoursMedium)
        {
            return 0.60m;
        }

        return 0.20m;
    }

    private static decimal ResolveInsuranceFactor(string insuranceStatus)
    {
        var normalized = (insuranceStatus ?? string.Empty).Trim().ToLowerInvariant();

        return normalized switch
        {
            "verified" => 0.10m,
            "unverified" => 1.00m,
            "not found" => 1.00m,
            "notfound" => 1.00m,
            "check unavailable" => 0.90m,
            "checkunavailable" => 0.90m,
            "not provided" => 0.60m,
            "notprovided" => 0.60m,
            _ => 0.70m,
        };
    }

    private static decimal Clamp01(decimal value)
    {
        return Math.Clamp(value, 0.00m, 1.00m);
    }
}
