using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.WalkIn.Contracts;

namespace PropelIQ.Api.Modules.WalkIn.Queries;

public interface ISearchWalkInPatientMatchesQuery
{
    Task<IReadOnlyList<WalkInPatientMatchResponse>> ExecuteAsync(
        string? name,
        string? phone,
        CancellationToken cancellationToken = default);
}

public sealed class SearchWalkInPatientMatchesQuery : ISearchWalkInPatientMatchesQuery
{
    private const int CandidateScanLimit = 300;
    private const int MaxResultCount = 10;

    private readonly PropelIQDbContext _dbContext;

    public SearchWalkInPatientMatchesQuery(PropelIQDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<WalkInPatientMatchResponse>> ExecuteAsync(
        string? name,
        string? phone,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = (name ?? string.Empty).Trim();
        var normalizedPhone = NormalizePhone(phone);

        if (string.IsNullOrWhiteSpace(normalizedName) && string.IsNullOrWhiteSpace(normalizedPhone))
        {
            return [];
        }

        var candidates = await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Role == UserRole.Patient)
            .OrderByDescending(user => user.CreatedAt)
            .Take(CandidateScanLimit)
            .ToListAsync(cancellationToken);

        var filtered = candidates
            .Where(user => IsNameMatch(user.FirstName, user.LastName, normalizedName))
            .Where(user => IsPhoneMatch(user.PhoneNumber, normalizedPhone))
            .Take(MaxResultCount)
            .Select(user => new WalkInPatientMatchResponse(
                PatientId: user.Id,
                FullName: BuildFullName(user.FirstName, user.LastName),
                PhoneNumber: user.PhoneNumber,
                Email: user.Email,
                IsActive: user.IsActive,
                CreatedAtUtc: DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc)))
            .ToArray();

        return filtered;
    }

    private static bool IsNameMatch(string? firstName, string? lastName, string normalizedName)
    {
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return true;
        }

        var fullName = BuildFullName(firstName, lastName);
        return fullName.Contains(normalizedName, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPhoneMatch(string? phoneNumber, string normalizedPhone)
    {
        if (string.IsNullOrWhiteSpace(normalizedPhone))
        {
            return true;
        }

        var candidate = NormalizePhone(phoneNumber);
        return candidate.Contains(normalizedPhone, StringComparison.Ordinal);
    }

    private static string BuildFullName(string? firstName, string? lastName)
    {
        return string.Join(' ', [firstName?.Trim() ?? string.Empty, lastName?.Trim() ?? string.Empty]).Trim();
    }

    private static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var digits = phone.Where(char.IsDigit).ToArray();
        return new string(digits);
    }
}
