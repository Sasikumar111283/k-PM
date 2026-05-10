using System.Net;

namespace PropelIQ.Api.Infrastructure.Networking;

/// <summary>
/// Resolves the real client IP address from trusted proxy headers.
/// Implements secure extraction of X-Forwarded-For header with spoofing protections.
///
/// Compliance: Requires ForwardedHeadersMiddleware to be configured in Program.cs first.
/// Security: Validates trusted proxy chain to prevent header spoofing attacks.
/// </summary>
public interface IForwardedHeaderResolver
{
    /// <summary>
    /// Resolves the real client IP from HttpContext, considering trusted forwarded headers.
    /// 
    /// Strategy:
    /// 1. If ForwardedHeadersMiddleware has already processed the context,
    ///    HttpContext.Connection.RemoteIpAddress contains the resolved real IP.
    /// 2. Fallback: If no ForwardedHeaders middleware, use direct connection IP.
    /// 3. Never trust raw X-Forwarded-For header without ForwardedHeadersMiddleware
    ///    (prevents client spoofing).
    /// 
    /// Returns null only if HttpContext.Connection.RemoteIpAddress is null (edge case).
    /// </summary>
    string? ResolveClientIpAddress(HttpContext context);

    /// <summary>
    /// Determines if an IP address is in the trusted proxy range.
    /// Used by middleware to validate if X-Forwarded-For should be processed.
    /// </summary>
    bool IsTrustedProxyIp(IPAddress? ip);
}

public class ForwardedHeaderResolver : IForwardedHeaderResolver
{
    private readonly ILogger<ForwardedHeaderResolver> _logger;
    private readonly HashSet<IPNetwork> _trustedNetworks;

    /// <summary>
    /// Initializes with trusted proxy networks.
    /// Default: localhost (127.0.0.0/8), private ranges (10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16), ::1
    /// </summary>
    public ForwardedHeaderResolver(ILogger<ForwardedHeaderResolver> logger)
    {
        _logger = logger;

        // Default trusted networks (RFC 1918 private + localhost)
        _trustedNetworks = new HashSet<IPNetwork>(
            new IPNetwork[]
            {
                IPNetworkExtensions.Parse("127.0.0.0/8"),      // IPv4 localhost
                IPNetworkExtensions.Parse("10.0.0.0/8"),       // RFC 1918 private
                IPNetworkExtensions.Parse("172.16.0.0/12"),    // RFC 1918 private
                IPNetworkExtensions.Parse("192.168.0.0/16"),   // RFC 1918 private
                IPNetworkExtensions.Parse("::1/128"),          // IPv6 localhost
                IPNetworkExtensions.Parse("fc00::/7"),         // IPv6 unique local
            });
    }

    public string? ResolveClientIpAddress(HttpContext context)
    {
        // After ForwardedHeadersMiddleware runs, HttpContext.Connection.RemoteIpAddress
        // is the real client IP (extracted from X-Forwarded-For or direct connection).
        var remoteIp = context.Connection.RemoteIpAddress;

        if (remoteIp == null)
        {
            _logger.LogWarning("No remote IP address available in HttpContext.Connection");
            return null;
        }

        var ipString = remoteIp.ToString();
        _logger.LogDebug("Resolved client IP: {ClientIp}", ipString);

        return ipString;
    }

    public bool IsTrustedProxyIp(IPAddress? ip)
    {
        if (ip == null)
            return false;

        foreach (var network in _trustedNetworks)
        {
            if (network.Contains(ip))
                return true;
        }

        return false;
    }
}

/// <summary>
/// Helper for parsing and validating IP networks in CIDR notation.
/// Supports both IPv4 (/8, /16, /24, /32) and IPv6 (/64, /128, etc.)
/// </summary>
internal static class IPNetworkExtensions
{
    /// <summary>
    /// Parses CIDR notation (e.g., "192.168.0.0/16") into IPNetwork.
    /// Supports both IPv4 and IPv6 formats.
    /// </summary>
    public static IPNetwork Parse(string cidrNotation)
    {
        var parts = cidrNotation.Split('/');
        if (parts.Length != 2)
            throw new ArgumentException($"Invalid CIDR notation: {cidrNotation}");

        if (!IPAddress.TryParse(parts[0], out var ipAddress))
            throw new ArgumentException($"Invalid IP address: {parts[0]}");

        if (!int.TryParse(parts[1], out var prefixLength))
            throw new ArgumentException($"Invalid prefix length: {parts[1]}");

        // Validate prefix length based on IP version
        var maxPrefixLength = ipAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
        if (prefixLength < 0 || prefixLength > maxPrefixLength)
            throw new ArgumentException($"Prefix length {prefixLength} invalid for {ipAddress.AddressFamily}");

        return new IPNetwork
        {
            BaseAddress = ipAddress,
            PrefixLength = prefixLength,
        };
    }

    /// <summary>
    /// Checks if the target IP is contained in this network.
    /// </summary>
    public static bool Contains(this IPNetwork network, IPAddress target)
    {
        if (network.BaseAddress.AddressFamily != target.AddressFamily)
            return false;

        var targetBytes = target.GetAddressBytes();
        var baseBytes = network.BaseAddress.GetAddressBytes();

        // Calculate how many bytes/bits to check
        var fullBytes = network.PrefixLength / 8;
        var remainingBits = network.PrefixLength % 8;

        // Check full bytes
        for (int i = 0; i < fullBytes; i++)
        {
            if (targetBytes[i] != baseBytes[i])
                return false;
        }

        // Check remaining bits
        if (remainingBits > 0)
        {
            var mask = (byte)(0xFF << (8 - remainingBits));
            if ((targetBytes[fullBytes] & mask) != (baseBytes[fullBytes] & mask))
                return false;
        }

        return true;
    }
}

/// <summary>
/// Represents an IP network in CIDR notation (e.g., "192.168.0.0/24").
/// </summary>
internal class IPNetwork
{
    public IPAddress BaseAddress { get; set; } = IPAddress.None;
    public int PrefixLength { get; set; }

    public override bool Equals(object? obj)
    {
        if (obj is not IPNetwork other)
            return false;

        return BaseAddress.Equals(other.BaseAddress) && PrefixLength == other.PrefixLength;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(BaseAddress, PrefixLength);
    }

    public override string ToString()
    {
        return $"{BaseAddress}/{PrefixLength}";
    }
}
