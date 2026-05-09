using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using PropelIQ.Api.Modules.AiGovernance.Models;

namespace PropelIQ.Api.Modules.AiGovernance.Services;

public sealed class ModelVersionPinningOptions
{
    public string ManifestStoragePath { get; set; } = "storage/ai-governance/model-version-manifest.json";
    public string ActiveModelVersion { get; set; } = string.Empty;
    public string ActiveArtifactHash { get; set; } = string.Empty;
    public string? PreviousModelVersion { get; set; }
    public string? PreviousArtifactHash { get; set; }
    public string? ActiveArtifactPath { get; set; }
    public string? PreviousArtifactPath { get; set; }
    public bool AutoUpdateAllowed { get; set; }
    public int RollbackWindowHours { get; set; } = 24;
}

public interface IModelVersionPinningService
{
    Task<ModelVersionManifestDto> GetCurrentManifestAsync(CancellationToken cancellationToken = default);
    Task<ModelVersionManifestDto> ValidateAndPersistAsync(CancellationToken cancellationToken = default);
    Task<RollbackReadinessDto> GetRollbackReadinessAsync(CancellationToken cancellationToken = default);
}

public sealed class ModelVersionPinningService : IModelVersionPinningService
{
    private static readonly Regex Sha256Pattern = new("^[a-fA-F0-9]{64}$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private readonly IOptionsMonitor<ModelVersionPinningOptions> _options;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ModelVersionPinningService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ModelVersionPinningService(
        IOptionsMonitor<ModelVersionPinningOptions> options,
        IWebHostEnvironment environment,
        ILogger<ModelVersionPinningService> logger)
    {
        _options = options;
        _environment = environment;
        _logger = logger;
    }

    public async Task<ModelVersionManifestDto> GetCurrentManifestAsync(CancellationToken cancellationToken = default)
    {
        var path = ResolveManifestPath(_options.CurrentValue.ManifestStoragePath);
        if (!File.Exists(path))
        {
            return await BuildManifestFromOptionsAsync(cancellationToken);
        }

        await using var stream = File.OpenRead(path);
        var manifest = await JsonSerializer.DeserializeAsync<ModelVersionManifestDto>(stream, JsonOptions, cancellationToken);
        if (manifest is null)
        {
            return await BuildManifestFromOptionsAsync(cancellationToken);
        }

        return manifest;
    }

    public async Task<ModelVersionManifestDto> ValidateAndPersistAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var manifest = await BuildManifestFromOptionsAsync(cancellationToken);
            var path = ResolveManifestPath(_options.CurrentValue.ManifestStoragePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            await using var stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, manifest, JsonOptions, cancellationToken);

            return manifest;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RollbackReadinessDto> GetRollbackReadinessAsync(CancellationToken cancellationToken = default)
    {
        var manifest = await GetCurrentManifestAsync(cancellationToken);
        var rollbackWindowHours = Math.Clamp(_options.CurrentValue.RollbackWindowHours, 1, 168);
        var windowEnds = manifest.DeployedAtUtc.AddHours(rollbackWindowHours);
        var hasPreviousPin = !string.IsNullOrWhiteSpace(manifest.PreviousModelVersion)
            && !string.IsNullOrWhiteSpace(manifest.PreviousArtifactHash);

        if (!manifest.PinningValid)
        {
            return new RollbackReadinessDto(
                RollbackReady: false,
                RollbackWindowHours: rollbackWindowHours,
                RollbackWindowEndsAtUtc: windowEnds,
                PreviousModelVersion: manifest.PreviousModelVersion,
                PreviousArtifactHash: manifest.PreviousArtifactHash,
                Reason: "Pinning validation failed for active artifact.");
        }

        if (!hasPreviousPin)
        {
            return new RollbackReadinessDto(
                RollbackReady: false,
                RollbackWindowHours: rollbackWindowHours,
                RollbackWindowEndsAtUtc: windowEnds,
                PreviousModelVersion: null,
                PreviousArtifactHash: null,
                Reason: "Previous pinned model artifact is not configured.");
        }

        if (DateTime.UtcNow > windowEnds)
        {
            return new RollbackReadinessDto(
                RollbackReady: false,
                RollbackWindowHours: rollbackWindowHours,
                RollbackWindowEndsAtUtc: windowEnds,
                PreviousModelVersion: manifest.PreviousModelVersion,
                PreviousArtifactHash: manifest.PreviousArtifactHash,
                Reason: "Rollback window has expired.");
        }

        return new RollbackReadinessDto(
            RollbackReady: true,
            RollbackWindowHours: rollbackWindowHours,
            RollbackWindowEndsAtUtc: windowEnds,
            PreviousModelVersion: manifest.PreviousModelVersion,
            PreviousArtifactHash: manifest.PreviousArtifactHash,
            Reason: null);
    }

    private async Task<ModelVersionManifestDto> BuildManifestFromOptionsAsync(CancellationToken cancellationToken)
    {
        var options = _options.CurrentValue;
        var now = DateTime.UtcNow;
        var errors = new List<string>();

        ValidateVersionPin(options.ActiveModelVersion, nameof(options.ActiveModelVersion), errors);
        ValidateSha256(options.ActiveArtifactHash, nameof(options.ActiveArtifactHash), errors);

        if (!string.IsNullOrWhiteSpace(options.PreviousModelVersion))
        {
            ValidateVersionPin(options.PreviousModelVersion, nameof(options.PreviousModelVersion), errors);
        }

        if (!string.IsNullOrWhiteSpace(options.PreviousArtifactHash))
        {
            ValidateSha256(options.PreviousArtifactHash, nameof(options.PreviousArtifactHash), errors);
        }

        if (options.AutoUpdateAllowed)
        {
            errors.Add("AutoUpdateAllowed must remain false for pinned model governance.");
        }

        if (!string.IsNullOrWhiteSpace(options.ActiveArtifactPath))
        {
            var activePath = ResolveContentPath(options.ActiveArtifactPath);
            var hashMismatch = await ValidateArtifactHashAsync(activePath, options.ActiveArtifactHash, cancellationToken);
            if (hashMismatch is not null)
            {
                errors.Add(hashMismatch);
            }
        }

        if (!string.IsNullOrWhiteSpace(options.PreviousArtifactPath)
            && !string.IsNullOrWhiteSpace(options.PreviousArtifactHash))
        {
            var previousPath = ResolveContentPath(options.PreviousArtifactPath);
            var hashMismatch = await ValidateArtifactHashAsync(previousPath, options.PreviousArtifactHash, cancellationToken);
            if (hashMismatch is not null)
            {
                errors.Add(hashMismatch);
            }
        }

        var validationMessage = errors.Count == 0 ? null : string.Join(" ", errors);
        if (errors.Count > 0)
        {
            _logger.LogError("AI model version pinning validation failed: {ValidationMessage}", validationMessage);
        }
        else
        {
            _logger.LogInformation("AI model version pinning validation passed for active model {ModelVersion}.", options.ActiveModelVersion);
        }

        var previous = options.PreviousModelVersion;
        var previousHash = options.PreviousArtifactHash;

        if (string.IsNullOrWhiteSpace(previous) || string.IsNullOrWhiteSpace(previousHash))
        {
            var existing = await TryReadExistingManifestAsync(cancellationToken);
            if (existing is not null && !string.Equals(existing.ActiveModelVersion, options.ActiveModelVersion, StringComparison.OrdinalIgnoreCase))
            {
                previous = existing.ActiveModelVersion;
                previousHash = existing.ActiveArtifactHash;
            }
        }

        return new ModelVersionManifestDto(
            ActiveModelVersion: options.ActiveModelVersion,
            ActiveArtifactHash: options.ActiveArtifactHash,
            PreviousModelVersion: previous,
            PreviousArtifactHash: previousHash,
            DeployedAtUtc: now,
            LastValidatedAtUtc: now,
            PinningValid: errors.Count == 0,
            ValidationMessage: validationMessage);
    }

    private async Task<ModelVersionManifestDto?> TryReadExistingManifestAsync(CancellationToken cancellationToken)
    {
        var path = ResolveManifestPath(_options.CurrentValue.ManifestStoragePath);
        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<ModelVersionManifestDto>(stream, JsonOptions, cancellationToken);
    }

    private static void ValidateVersionPin(string? value, string fieldName, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{fieldName} is required.");
            return;
        }

        var lowered = value.Trim().ToLowerInvariant();
        if (lowered is "latest" or "main" or "master")
        {
            errors.Add($"{fieldName} cannot be implicit or moving reference ({value}).");
        }
    }

    private static void ValidateSha256(string? value, string fieldName, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value) || !Sha256Pattern.IsMatch(value.Trim()))
        {
            errors.Add($"{fieldName} must be a 64-character SHA-256 hex value.");
        }
    }

    private async Task<string?> ValidateArtifactHashAsync(string absolutePath, string expectedHash, CancellationToken cancellationToken)
    {
        if (!File.Exists(absolutePath))
        {
            return $"Pinned artifact path is missing: {absolutePath}";
        }

        await using var stream = File.OpenRead(absolutePath);
        using var hasher = SHA256.Create();
        var hash = await hasher.ComputeHashAsync(stream, cancellationToken);
        var hashString = Convert.ToHexString(hash).ToLowerInvariant();

        if (!string.Equals(hashString, expectedHash.Trim().ToLowerInvariant(), StringComparison.Ordinal))
        {
            return $"Pinned artifact hash mismatch for {absolutePath}.";
        }

        return null;
    }

    private string ResolveManifestPath(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(_environment.ContentRootPath, normalized));
    }

    private string ResolveContentPath(string path)
    {
        if (Path.IsPathRooted(path))
        {
            return path;
        }

        return Path.GetFullPath(Path.Combine(_environment.ContentRootPath, path.Replace('/', Path.DirectorySeparatorChar)));
    }
}

public sealed class ModelVersionPinningStartupValidationHostedService : IHostedService
{
    private readonly IModelVersionPinningService _service;
    private readonly ILogger<ModelVersionPinningStartupValidationHostedService> _logger;

    public ModelVersionPinningStartupValidationHostedService(
        IModelVersionPinningService service,
        ILogger<ModelVersionPinningStartupValidationHostedService> logger)
    {
        _service = service;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var manifest = await _service.ValidateAndPersistAsync(cancellationToken);
        if (!manifest.PinningValid)
        {
            throw new InvalidOperationException($"Pinned model validation failed: {manifest.ValidationMessage}");
        }

        _logger.LogInformation(
            "Model pinning startup validation complete. ActiveModelVersion={ActiveModelVersion}, PreviousModelVersion={PreviousModelVersion}",
            manifest.ActiveModelVersion,
            manifest.PreviousModelVersion ?? "none");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
