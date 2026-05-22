namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record ProfileViewResponse(
    string Email,
    string FirstName,
    string LastName,
    DateOnly? DateOfBirth,
    string? BiologicalSex,
    string? Address,
    string? PhoneNumber,
    string? InsuranceProviderName,
    string? InsuranceMemberId,
    bool EmailRemindersEnabled,
    bool SmsRemindersEnabled
);
