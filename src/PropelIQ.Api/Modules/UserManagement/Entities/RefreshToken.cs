namespace PropelIQ.Api.Modules.UserManagement.Entities;

public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;

    // SHA-256 of the raw token — raw value is never persisted (OWASP A02: Cryptographic Failures)
    public string TokenHash { get; set; } = string.Empty;

    // Groups all tokens issued from a single login event for family-based replay revocation
    public string FamilyId { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
}
