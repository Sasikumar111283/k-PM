namespace PropelIQ.Api.Modules.AiGovernance.Models;

public sealed record ModelVersionManifestDto(
    string ActiveModelVersion,
    string ActiveArtifactHash,
    string? PreviousModelVersion,
    string? PreviousArtifactHash,
    DateTime DeployedAtUtc,
    DateTime LastValidatedAtUtc,
    bool PinningValid,
    string? ValidationMessage);

public sealed record RollbackReadinessDto(
    bool RollbackReady,
    int RollbackWindowHours,
    DateTime? RollbackWindowEndsAtUtc,
    string? PreviousModelVersion,
    string? PreviousArtifactHash,
    string? Reason);

public sealed record AgreementRateSnapshotDto(
    decimal AgreementRate,
    int SampleSize,
    DateTime CapturedAtUtc,
    string Source);

public sealed record AgreementRateAlertStateDto(
    bool AlertActive,
    decimal? LatestAgreementRate,
    int LatestSampleSize,
    DateTime? LatestEvaluatedAtUtc,
    DateTime? WatchWindowEndsAtUtc,
    bool RollbackReady,
    string ActiveModelVersion,
    string? PreviousModelVersion,
    string? AlertReason);
