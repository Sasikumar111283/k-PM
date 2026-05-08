using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Risk.Models;

public sealed record NoShowRiskRuleInput(
    int PriorNoShowCount,
    double LeadTimeHours,
    string InsurancePreCheckStatus,
    bool IsIntakeCompleted,
    bool IsNewPatient);

public sealed record NoShowRiskComputationResult(
    decimal Score,
    NoShowRiskLevel Level,
    bool IsNewPatientIndicator,
    bool UsedFallback,
    string ReasonCode);
