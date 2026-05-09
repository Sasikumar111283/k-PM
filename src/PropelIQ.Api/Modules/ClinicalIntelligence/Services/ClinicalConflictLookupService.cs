using System.Text.Json;
using System.Text.Json.Serialization;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Services;

public sealed record ClinicalConflictLookupCatalog(
    bool IsReady,
    string? SourcePath,
    IReadOnlyList<MedicationInteractionRule> MedicationInteractions,
    IReadOnlyList<DiagnosisContradictionRule> DiagnosisContradictions);

public sealed record MedicationInteractionRule(
    string FirstMedication,
    string SecondMedication,
    ConflictSeverity Severity,
    string Summary);

public sealed record DiagnosisContradictionRule(
    string FirstDiagnosis,
    string SecondDiagnosis,
    ConflictSeverity Severity,
    string Summary);

public interface IClinicalConflictLookupService
{
    ClinicalConflictLookupCatalog LoadCatalog();
}

public sealed class ClinicalConflictLookupService : IClinicalConflictLookupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IHostEnvironment _hostEnvironment;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ClinicalConflictLookupService> _logger;
    private ClinicalConflictLookupCatalog? _cachedCatalog;
    private DateTime? _cachedFileWriteTimeUtc;

    public ClinicalConflictLookupService(
        IHostEnvironment hostEnvironment,
        IConfiguration configuration,
        ILogger<ClinicalConflictLookupService> logger)
    {
        _hostEnvironment = hostEnvironment;
        _configuration = configuration;
        _logger = logger;
    }

    public ClinicalConflictLookupCatalog LoadCatalog()
    {
        var relativePath = _configuration["ClinicalConflicts:InteractionCachePath"]
            ?? Path.Combine("Modules", "ClinicalIntelligence", "Data", "clinical-conflict-cache.json");

        var fullPath = Path.IsPathRooted(relativePath)
            ? relativePath
            : Path.GetFullPath(Path.Combine(_hostEnvironment.ContentRootPath, relativePath));

        if (!File.Exists(fullPath))
        {
            if (_cachedCatalog is null || _cachedCatalog.IsReady)
            {
                _logger.LogWarning(
                    "Clinical conflict interaction cache not found. Conflict detection will be deferred. CachePath={CachePath}",
                    fullPath);
            }

            _cachedCatalog = new ClinicalConflictLookupCatalog(false, fullPath, [], []);
            _cachedFileWriteTimeUtc = null;
            return _cachedCatalog;
        }

        var fileWriteTimeUtc = File.GetLastWriteTimeUtc(fullPath);
        if (_cachedCatalog is not null && _cachedFileWriteTimeUtc == fileWriteTimeUtc)
        {
            return _cachedCatalog;
        }

        try
        {
            using var stream = File.OpenRead(fullPath);
            var payload = JsonSerializer.Deserialize<ClinicalConflictCacheDocument>(stream, JsonOptions)
                ?? throw new InvalidOperationException("Clinical conflict interaction cache was empty.");

            var catalog = new ClinicalConflictLookupCatalog(
                true,
                fullPath,
                payload.MedicationInteractions
                    .Select(rule => new MedicationInteractionRule(
                        Normalize(rule.FirstMedication),
                        Normalize(rule.SecondMedication),
                        rule.Severity,
                        rule.Summary))
                    .ToList(),
                payload.DiagnosisContradictions
                    .Select(rule => new DiagnosisContradictionRule(
                        Normalize(rule.FirstDiagnosis),
                        Normalize(rule.SecondDiagnosis),
                        rule.Severity,
                        rule.Summary))
                    .ToList());

            _cachedCatalog = catalog;
            _cachedFileWriteTimeUtc = fileWriteTimeUtc;
            return catalog;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Clinical conflict interaction cache could not be loaded. Conflict detection will be deferred. CachePath={CachePath}",
                fullPath);

            _cachedCatalog = new ClinicalConflictLookupCatalog(false, fullPath, [], []);
            _cachedFileWriteTimeUtc = fileWriteTimeUtc;
            return _cachedCatalog;
        }
    }

    private static string Normalize(string value)
    {
        var filtered = value.ToLowerInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray();
        return new string(filtered);
    }

    private sealed record ClinicalConflictCacheDocument(
        IReadOnlyList<MedicationInteractionRule> MedicationInteractions,
        IReadOnlyList<DiagnosisContradictionRule> DiagnosisContradictions);
}