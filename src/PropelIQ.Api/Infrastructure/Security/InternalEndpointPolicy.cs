using System.Net;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// Guards AI-adjacent HTTP base URLs so PHI-bearing inference calls never egress to public endpoints.
/// Accepts localhost/loopback, private RFC1918 ranges, and *.internal hostnames.
/// </summary>
public static class InternalEndpointPolicy
{
    public static Uri RequireInternalBaseUrl(string? configuredBaseUrl, string configurationKey)
    {
        var value = string.IsNullOrWhiteSpace(configuredBaseUrl)
            ? "http://localhost:5050"
            : configuredBaseUrl;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"Configuration key '{configurationKey}' is not a valid absolute URI.");
        }

        if (!IsInternalHost(uri.Host))
        {
            throw new InvalidOperationException(
                $"Configuration key '{configurationKey}' must target localhost or an internal network endpoint.");
        }

        return uri;
    }

    private static bool IsInternalHost(string host)
    {
        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!IPAddress.TryParse(host, out var address))
        {
            return false;
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return bytes[0] == 10
                   || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                   || (bytes[0] == 192 && bytes[1] == 168);
        }

        // Unique local range fc00::/7
        return address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6
               && (bytes[0] & 0xFE) == 0xFC;
    }
}