using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// Health check for Data Protection keyring accessibility and integrity.
/// Validates keyring directory exists, is accessible, and contains key material.
/// Fails fast during application startup; runs as health check endpoint during runtime.
///
/// Compliance: Ensures keyring availability for PHI encryption/decryption operations.
/// Alerts operations to key rotation issues (e.g., keys near retirement).
/// </summary>
public class KeyRingHealthCheck : IHealthCheck
{
    private readonly DataProtectionOptions _options;
    private readonly ILogger<KeyRingHealthCheck> _logger;

    public KeyRingHealthCheck(
        IOptions<DataProtectionOptions> options,
        ILogger<KeyRingHealthCheck> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Checks keyring health:
    /// 1. Directory exists and is accessible
    /// 2. Keyring contains at least one key file (*.xml)
    /// 3. Current key ID (if configured) points to accessible key
    /// 4. Retired keys are still discoverable (for backward compatibility)
    /// </summary>
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext? context, CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>();

        try
        {
            // Validate keyring directory exists
            if (!Directory.Exists(_options.KeyRingPath))
            {
                _logger.LogError("KeyRing directory does not exist: {KeyRingPath}", _options.KeyRingPath);
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    "KeyRing directory not found",
                    data: new Dictionary<string, object>
                    {
                        { "keyring_path", _options.KeyRingPath },
                        { "status", "missing_directory" }
                    }));
            }

            data["keyring_path"] = _options.KeyRingPath;

            // Check read/write accessibility
            var testFile = Path.Combine(_options.KeyRingPath, ".propeliq-health-check");
            try
            {
                File.WriteAllText(testFile, "health_check");
                File.Delete(testFile);
                data["accessibility"] = "read_write_ok";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KeyRing directory is not writable: {KeyRingPath}", _options.KeyRingPath);
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    "KeyRing directory not writable",
                    data: new Dictionary<string, object>
                    {
                        { "keyring_path", _options.KeyRingPath },
                        { "error", ex.Message },
                        { "status", "access_denied" }
                    }));
            }

            // Check for key material (*.xml files)
            var keyFiles = Directory.GetFiles(_options.KeyRingPath, "*.xml");
            data["key_files_count"] = keyFiles.Length;

            if (keyFiles.Length == 0)
            {
                _logger.LogWarning("No key files found in keyring: {KeyRingPath}. " +
                    "Data Protection will generate default keys on first use.", _options.KeyRingPath);
                return Task.FromResult(HealthCheckResult.Degraded(
                    "No key files found (will be generated on first use)",
                    data: new Dictionary<string, object>
                    {
                        { "keyring_path", _options.KeyRingPath },
                        { "key_files_count", 0 },
                        { "status", "keys_will_be_generated" }
                    }));
            }

            // Validate current key ID if configured
            if (!string.IsNullOrEmpty(_options.CurrentKeyId))
            {
                data["current_key_id"] = _options.CurrentKeyId;
                var currentKeyFile = Path.Combine(_options.KeyRingPath, $"{_options.CurrentKeyId}.xml");
                if (!File.Exists(currentKeyFile))
                {
                    _logger.LogWarning("Current key ID does not match any key file: {CurrentKeyId}", _options.CurrentKeyId);
                    data["current_key_status"] = "key_file_missing";
                }
                else
                {
                    data["current_key_status"] = "found";
                }
            }

            // Parse and validate retired key IDs
            if (!string.IsNullOrEmpty(_options.RetiredKeyIds))
            {
                var retiredIds = _options.RetiredKeyIds.Split(',').Select(id => id.Trim()).Where(id => !string.IsNullOrEmpty(id)).ToList();
                data["retired_key_ids_configured"] = retiredIds.Count;

                var missingRetiredKeys = new List<string>();
                foreach (var retiredId in retiredIds)
                {
                    var retiredKeyFile = Path.Combine(_options.KeyRingPath, $"{retiredId}.xml");
                    if (!File.Exists(retiredKeyFile))
                    {
                        missingRetiredKeys.Add(retiredId);
                    }
                }

                if (missingRetiredKeys.Count > 0)
                {
                    _logger.LogWarning("Retired key files not found (data encrypted with these keys may not decrypt): {MissingKeys}",
                        string.Join(", ", missingRetiredKeys));
                    data["missing_retired_keys"] = missingRetiredKeys;
                    return Task.FromResult(HealthCheckResult.Degraded(
                        $"Missing {missingRetiredKeys.Count} retired key file(s) - historical data may not decrypt",
                        data: data));
                }

                data["retired_keys_status"] = "all_found";
            }

            // All checks passed
            _logger.LogDebug("KeyRing health check passed: {KeyFilesCount} key files, protection strategy: {ProtectionStrategy}",
                keyFiles.Length, _options.ProtectionStrategy);

            return Task.FromResult(HealthCheckResult.Healthy(
                "KeyRing is accessible and contains valid keys",
                data: data));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "KeyRing health check failed");
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"KeyRing health check failed: {ex.Message}",
                ex,
                data: data));
        }
    }
}

/// <summary>
/// Startup validation for KeyRing configuration.
/// Implements IValidateOptions to fail fast on misconfiguration before HTTP requests are handled.
/// </summary>
public class KeyRingConfigurationValidator : IValidateOptions<DataProtectionOptions>
{
    private readonly ILogger<KeyRingConfigurationValidator> _logger;

    public KeyRingConfigurationValidator(ILogger<KeyRingConfigurationValidator> logger)
    {
        _logger = logger;
    }

    public ValidateOptionsResult Validate(string? name, DataProtectionOptions options)
    {
        // Validate protection strategy
        var validStrategies = new[] { "DPAPI", "None", "NONE", null };
        if (!validStrategies.Contains(options.ProtectionStrategy))
        {
            var error = $"Invalid DataProtection:ProtectionStrategy '{options.ProtectionStrategy}'. " +
                "Allowed values: 'DPAPI', 'None'. Failing application startup.";
            _logger.LogError(error);
            return ValidateOptionsResult.Fail(error);
        }

        // Validate keyring path is configured
        if (string.IsNullOrWhiteSpace(options.KeyRingPath))
        {
            var error = "DataProtection:KeyRingPath is not configured. Failing application startup.";
            _logger.LogError(error);
            return ValidateOptionsResult.Fail(error);
        }

        // Validate keyring path is outside app root
        var normalizedKeyRing = Path.GetFullPath(options.KeyRingPath);
        var normalizedAppRoot = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
        if (normalizedKeyRing.StartsWith(normalizedAppRoot, StringComparison.OrdinalIgnoreCase))
        {
            var error = $"DataProtection:KeyRingPath must be outside application directory. " +
                $"Keyring: '{normalizedKeyRing}', AppRoot: '{normalizedAppRoot}'. Failing application startup.";
            _logger.LogError(error);
            return ValidateOptionsResult.Fail(error);
        }

        _logger.LogInformation("KeyRing configuration validated: Path={Path}, Strategy={Strategy}",
            normalizedKeyRing, options.ProtectionStrategy);
        return ValidateOptionsResult.Success();
    }
}
