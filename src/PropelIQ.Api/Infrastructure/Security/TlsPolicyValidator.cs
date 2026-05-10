using System.Security.Authentication;
using Microsoft.Extensions.Options;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// Fails startup when transport security settings would allow plaintext HTTP service or legacy TLS negotiation.
/// </summary>
public sealed class TlsPolicyValidator : IValidateOptions<TlsPolicyOptions>
{
    public ValidateOptionsResult Validate(string? name, TlsPolicyOptions options)
    {
        List<string> failures = [];

        if (!options.RequireHttps)
        {
            failures.Add($"{TlsPolicyOptions.SectionName}:RequireHttps must remain true.");
        }

        if (options.HttpsPort is <= 0 or > 65535)
        {
            failures.Add($"{TlsPolicyOptions.SectionName}:HttpsPort must be null or a valid TCP port.");
        }

        if (options.HstsMaxAgeDays < 30)
        {
            failures.Add($"{TlsPolicyOptions.SectionName}:HstsMaxAgeDays must be at least 30.");
        }

        if (options.CertificateExpiryWarningDays < 30)
        {
            failures.Add($"{TlsPolicyOptions.SectionName}:CertificateExpiryWarningDays must be at least 30.");
        }

        if (options.ForwardLimit < 1)
        {
            failures.Add($"{TlsPolicyOptions.SectionName}:ForwardLimit must be at least 1.");
        }

        try
        {
            var minimumTlsVersion = options.ParseMinimumTlsVersion();
            if (minimumTlsVersion is not SslProtocols.Tls12 and not SslProtocols.Tls13)
            {
                failures.Add($"{TlsPolicyOptions.SectionName}:MinimumTlsVersion must be Tls12 or Tls13.");
            }

            if (minimumTlsVersion == SslProtocols.Tls13 && !options.AllowTls13)
            {
                failures.Add($"{TlsPolicyOptions.SectionName}:AllowTls13 cannot be false when MinimumTlsVersion is Tls13.");
            }

            _ = options.ParseKnownProxyAddresses();
            _ = options.ParseKnownProxyNetworks();
        }
        catch (Exception exception)
        {
            failures.Add(exception.Message);
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
