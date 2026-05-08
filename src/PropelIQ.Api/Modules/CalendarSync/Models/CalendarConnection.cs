namespace PropelIQ.Api.Modules.CalendarSync.Models;

public class CalendarConnection
{
    public Guid ConnectionId { get; set; } = Guid.NewGuid();
    public string PatientId { get; set; } = string.Empty;
    public CalendarProvider Provider { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string? RefreshToken { get; set; }
    public DateTime? AccessTokenExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime LastAuthorizedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastFailureAtUtc { get; set; }
    public string? LastFailureCode { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
