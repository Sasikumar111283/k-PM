using System.Globalization;
using System.Net;
using System.Security.Authentication;
using ForwardedIpNetwork = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// Strongly typed transport security settings for HTTPS enforcement, forwarded-header trust, and inbound TLS protocol policy.
/// </summary>
public sealed class TlsPolicyOptions
{
    public const string SectionName = "TlsPolicy";

    /// <summary>
    /// Rejects startup when HTTPS enforcement is disabled.
    /// </summary>
    public bool RequireHttps { get; init; } = true;

    /// <summary>
    /// When true, insecure HTTP requests are rejected instead of redirected.
    /// </summary>
    public bool RejectInsecureHttpRequests { get; init; }

    /// <summary>
    /// Optional HTTPS port used by redirection middleware when the host cannot infer the secure port.
    /// </summary>
    public int? HttpsPort { get; init; }

    /// <summary>
    /// Minimum inbound TLS protocol accepted by Kestrel.
    /// </summary>
    public string MinimumTlsVersion { get; init; } = nameof(SslProtocols.Tls12);

    /// <summary>
    /// Enables TLS 1.3 in addition to the minimum required version when supported by the OS.
    /// </summary>
    public bool AllowTls13 { get; init; } = true;

    /// <summary>
    /// Max-Age value for the Strict-Transport-Security response header.
    /// </summary>
    public int HstsMaxAgeDays { get; init; } = 365;

    /// <summary>
    /// Alert threshold for certificate expiry monitoring.
    /// </summary>
    public int CertificateExpiryWarningDays { get; init; } = 30;

    /// <summary>
    /// Maximum number of trusted proxy hops.
    /// </summary>
    public int ForwardLimit { get; init; } = 2;

    /// <summary>
    /// Explicit proxy IP addresses trusted to forward scheme and client IP headers.
    /// </summary>
    public string[] KnownProxies { get; init; } = [];

    /// <summary>
    /// Explicit proxy CIDR ranges trusted to forward scheme and client IP headers.
    /// </summary>
    public string[] KnownNetworks { get; init; } = [];

    public SslProtocols ParseMinimumTlsVersion()
    {
        if (!Enum.TryParse(MinimumTlsVersion, ignoreCase: true, out SslProtocols parsedProtocol))
        {
            throw new InvalidOperationException($"{SectionName}:MinimumTlsVersion value '{MinimumTlsVersion}' is not a valid TLS protocol.");
        }

        return parsedProtocol;
    }

    public SslProtocols GetEnabledProtocols()
    {
        var minimumTlsVersion = ParseMinimumTlsVersion();
        return minimumTlsVersion == SslProtocols.Tls13
            ? SslProtocols.Tls13
            : AllowTls13
                ? SslProtocols.Tls12 | SslProtocols.Tls13
                : SslProtocols.Tls12;
    }

    public IReadOnlyCollection<IPAddress> ParseKnownProxyAddresses()
    {
        return KnownProxies
            .Where(proxy => !string.IsNullOrWhiteSpace(proxy))
            .Select(IPAddress.Parse)
            .ToArray();
    }

    public IReadOnlyCollection<ForwardedIpNetwork> ParseKnownProxyNetworks()
    {
        return KnownNetworks
            .Where(network => !string.IsNullOrWhiteSpace(network))
            .Select(ParseNetwork)
            .ToArray();
    }

    private static ForwardedIpNetwork ParseNetwork(string cidr)
    {
        var segments = cidr.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length != 2)
        {
            throw new InvalidOperationException($"Trusted proxy network '{cidr}' must use CIDR notation such as 10.0.0.0/24.");
        }

        return new ForwardedIpNetwork(
            IPAddress.Parse(segments[0]),
            int.Parse(segments[1], CultureInfo.InvariantCulture));
    }
}
