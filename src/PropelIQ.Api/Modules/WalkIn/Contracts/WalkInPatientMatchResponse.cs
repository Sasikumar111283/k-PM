namespace PropelIQ.Api.Modules.WalkIn.Contracts;

public sealed record WalkInPatientMatchResponse(
    string PatientId,
    string FullName,
    string? PhoneNumber,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc);
