namespace PropelIQ.Api.Modules.CalendarSync.Models;

public sealed class CalendarSyncOptions
{
    public string FrontendBaseUrl { get; set; } = string.Empty;
    public string LocationPlaceholder { get; set; } = "Location to be confirmed";
    public int OAuthStateExpiryMinutes { get; set; } = 10;
    public CalendarProviderOptions Google { get; set; } = new();
    public CalendarProviderOptions Microsoft { get; set; } = new();
}

public sealed class CalendarProviderOptions
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
    public string AuthorizationEndpoint { get; set; } = string.Empty;
    public string TokenEndpoint { get; set; } = string.Empty;
    public string[] Scopes { get; set; } = [];
}
