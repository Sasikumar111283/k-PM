namespace PropelIQ.Api.Modules.Scheduling.Models;

public sealed record AppointmentInsuranceDetailResponse(
    string Status,
    string Disclaimer,
    bool IsSoftCheckOnly);

public sealed record AppointmentRiskDetailResponse(
    string Level,
    string Label,
    string Icon,
    string Tone);

public sealed record AppointmentDetailResponse(
    Guid AppointmentId,
    string PatientId,
    Guid SlotId,
    DateTime SlotStartDateTimeUtc,
    DateTime SlotEndDateTimeUtc,
    string AppointmentType,
    string Status,
    AppointmentInsuranceDetailResponse Insurance,
    AppointmentRiskDetailResponse Risk);