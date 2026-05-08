namespace PropelIQ.Api.Modules.UserManagement.Models;

public sealed record ProfileViewResponse(
    string Email,
    string FirstName,
    string LastName,
    DateOnly? DateOfBirth,
    string? PhoneNumber,
    string? InsuranceProviderName,
    string? InsuranceMemberId
);
