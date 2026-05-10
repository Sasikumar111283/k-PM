using System.IO;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.DataProtection;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// Strongly-typed options for Data Protection API configuration.
/// Supports keyring path validation, external key protection (DPAPI-at-rest),
/// and key rotation tracking for compliance.
/// </summary>
public class DataProtectionOptions
{
    /// <summary>
    /// Absolute path to keyring directory (must be outside application root).
    /// Windows: C:\PropelIQ\KeyRing, Unix: /var/lib/propeliq/keyring
    /// </summary>
    public string KeyRingPath { get; set; } = string.Empty;

    /// <summary>
    /// External key protection strategy: "None" | "DPAPI" (Windows only)
    /// "DPAPI": Keys encrypted at rest using machine/user DPAPI (requires key storage ACLs)
    /// "None": Keys stored unencrypted (not recommended for production)
    /// </summary>
    public string ProtectionStrategy { get; set; } = "DPAPI";

    /// <summary>
    /// Current active key ID for key rotation tracking.
    /// Used to identify which key encrypted data (stored in metadata).
    /// </summary>
    public string? CurrentKeyId { get; set; }

    /// <summary>
    /// Comma-separated list of retired key IDs (for historical decryption compatibility).
    /// Keys in this list remain available for decryption but new data uses CurrentKeyId.
    /// Format: "key-id-1,key-id-2,key-id-3"
    /// </summary>
    public string? RetiredKeyIds { get; set; }
}

public static class EncryptionServiceExtensions
{
    public static IServiceCollection AddEncryptionService(this IServiceCollection services, IConfiguration configuration)
    {
        var dataProtectionConfig = configuration.GetSection("DataProtection").Get<DataProtectionOptions>();
        if (dataProtectionConfig == null)
        {
            throw new InvalidOperationException(
                "DataProtection configuration section is missing from appsettings.json.");
        }

        ValidateKeyRingPath(dataProtectionConfig.KeyRingPath);

        var keyRingDirectory = new DirectoryInfo(dataProtectionConfig.KeyRingPath);
        Directory.CreateDirectory(dataProtectionConfig.KeyRingPath);

        var builder = services.AddDataProtection()
            .PersistKeysToFileSystem(keyRingDirectory)
            .SetApplicationName("PropelIQ.PHI.v1");

        // Apply external key protection based on configuration
        switch (dataProtectionConfig.ProtectionStrategy?.ToUpperInvariant())
        {
            case "DPAPI":
                // On Windows, protect keys at rest using machine DPAPI (requires elevated privileges or ASPNET user)
                // On other platforms, no-op (keys stored as-is; rely on filesystem permissions)
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    builder.ProtectKeysWithDpapi(protectToLocalMachine: true);
                }
                break;

            case "NONE":
            case null:
                // Keys stored unencrypted; rely on filesystem permissions only
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown DataProtection:ProtectionStrategy '{dataProtectionConfig.ProtectionStrategy}'. " +
                    "Allowed values: 'DPAPI', 'None'.");
        }

        services.AddSingleton<IEncryptionService, DataProtectionEncryptionService>();
        services.Configure<DataProtectionOptions>(configuration.GetSection("DataProtection"));

        return services;
    }

    /// <summary>
    /// Validates keyring path is outside application directory and accessible.
    /// Throws InvalidOperationException if validation fails.
    /// </summary>
    private static void ValidateKeyRingPath(string keyRingPath)
    {
        if (string.IsNullOrWhiteSpace(keyRingPath))
        {
            throw new InvalidOperationException(
                "DataProtection:KeyRingPath is not configured. " +
                "Set this to an ACL-restricted directory path outside the application directory.");
        }

        // Normalize paths to ensure consistent comparison
        var normalizedKeyRing = Path.GetFullPath(keyRingPath);
        var normalizedAppRoot = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);

        // Check if keyring is inside application root
        if (normalizedKeyRing.StartsWith(normalizedAppRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"DataProtection:KeyRingPath must be outside the application directory. " +
                $"Current keyring: '{normalizedKeyRing}', App root: '{normalizedAppRoot}'. " +
                "For security, store encryption keys outside deployed application to prevent accidental exposure.");
        }

        // Check if path is accessible (will fail if permissions are insufficient)
        try
        {
            var testFile = Path.Combine(keyRingPath, ".propeliq-keyring-test");
            File.WriteAllText(testFile, "test");
            File.Delete(testFile);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"DataProtection:KeyRingPath '{keyRingPath}' is not accessible or writable. " +
                "Ensure directory exists and application has read/write permissions. " +
                $"Error: {ex.Message}", ex);
        }
    }
}
