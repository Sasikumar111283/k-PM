using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using PropelIQ.Api.Modules.Intake.Models;

namespace PropelIQ.Api.Modules.Intake.Services;

public sealed class IntakeModeTransitionService : IIntakeModeTransitionService
{
    private static readonly TimeSpan SnapshotTtl = TimeSpan.FromHours(24);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly IDistributedCache _cache;
    private readonly IConversationalIntakeService _conversationalIntakeService;
    private readonly IManualIntakeService _manualIntakeService;
    private readonly ILogger<IntakeModeTransitionService> _logger;

    public IntakeModeTransitionService(
        IDistributedCache cache,
        IConversationalIntakeService conversationalIntakeService,
        IManualIntakeService manualIntakeService,
        ILogger<IntakeModeTransitionService> logger)
    {
        _cache = cache;
        _conversationalIntakeService = conversationalIntakeService;
        _manualIntakeService = manualIntakeService;
        _logger = logger;
    }

    public async Task<IntakeModeSnapshotDto> ExportAiToManualAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        var aiSnapshot = await _conversationalIntakeService.ExportConfirmedSnapshotAsync(
            appointmentId,
            patientId,
            cancellationToken);

        var current = await LoadSnapshotAsync(appointmentId, cancellationToken);
        var merged = MergeSnapshots(
            appointmentId,
            current,
            aiSnapshot,
            activeMode: "manual");

        await SaveSnapshotAsync(merged, cancellationToken);

        return merged;
    }

    public async Task<IntakeModeSnapshotDto> ExportManualToAiAsync(
        Guid appointmentId,
        string patientId,
        ManualCarryoverRequest request,
        CancellationToken cancellationToken = default)
    {
        var manualSnapshot = await _manualIntakeService.ExportManualSnapshotAsync(
            appointmentId,
            patientId,
            request,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(manualSnapshot.Vitals))
        {
            manualSnapshot.Notes.Add(new IntakeTransitionNoteDto
            {
                Code = "UNMAPPABLE_FIELD",
                Field = "Vitals",
                SourceMode = "manual",
                Message = "Vitals are preserved for manual mode but excluded from conversational AI categories.",
            });
        }

        var current = await LoadSnapshotAsync(appointmentId, cancellationToken);
        var merged = MergeSnapshots(
            appointmentId,
            current,
            manualSnapshot,
            activeMode: "conversational");

        await SaveSnapshotAsync(merged, cancellationToken);

        return merged;
    }

    public async Task<IntakeModeSnapshotDto?> RestoreSnapshotAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(appointmentId, cancellationToken);
        if (snapshot is not null)
        {
            // Ownership validation is delegated to conversational service.
            await _conversationalIntakeService.GetSessionAsync(appointmentId, patientId, cancellationToken);
            return snapshot;
        }

        // Fall back to canonical session source(s) when cache is empty.
        var aiSnapshot = await _conversationalIntakeService.ExportConfirmedSnapshotAsync(
            appointmentId,
            patientId,
            cancellationToken);

        if (HasContent(aiSnapshot))
        {
            aiSnapshot.ActiveMode = "conversational";
            await SaveSnapshotAsync(aiSnapshot, cancellationToken);
            return aiSnapshot;
        }

        var (manualLoad, availability) = await _manualIntakeService.LoadIntakeAsync(
            appointmentId,
            patientId,
            cancellationToken);

        if (manualLoad is null)
        {
            return null;
        }

        var manualSnapshot = new IntakeModeSnapshotDto
        {
            AppointmentId = appointmentId,
            ActiveMode = availability.ActiveMode == "manual" ? "manual" : "conversational",
            LastUpdatedAtUtc = manualLoad.LastEditedAt,
            MedicalHistory = NormalizeText(manualLoad.MedicalHistory),
            Medications = NormalizeText(manualLoad.Medications),
            Allergies = NormalizeText(manualLoad.Allergies),
            Symptoms = NormalizeText(manualLoad.Symptoms),
            Vitals = NormalizeText(manualLoad.Vitals),
        };

        manualSnapshot.HistoryItems.AddRange(ToItems(manualSnapshot.MedicalHistory));
        manualSnapshot.MedicationItems.AddRange(ToItems(manualSnapshot.Medications));
        manualSnapshot.AllergyItems.AddRange(ToItems(manualSnapshot.Allergies));
        manualSnapshot.SymptomItems.AddRange(ToItems(manualSnapshot.Symptoms));

        await SaveSnapshotAsync(manualSnapshot, cancellationToken);
        return manualSnapshot;
    }

    private static IntakeModeSnapshotDto MergeSnapshots(
        Guid appointmentId,
        IntakeModeSnapshotDto? current,
        IntakeModeSnapshotDto incoming,
        string activeMode)
    {
        var result = new IntakeModeSnapshotDto
        {
            AppointmentId = appointmentId,
            ActiveMode = activeMode,
            LastUpdatedAtUtc = DateTime.UtcNow,
            MedicalHistory = PreferIncoming(current?.MedicalHistory, incoming.MedicalHistory),
            Medications = PreferIncoming(current?.Medications, incoming.Medications),
            Allergies = PreferIncoming(current?.Allergies, incoming.Allergies),
            Symptoms = PreferIncoming(current?.Symptoms, incoming.Symptoms),
            Vitals = PreferIncoming(current?.Vitals, incoming.Vitals),
        };

        result.HistoryItems.AddRange(MergeItems(current?.HistoryItems, incoming.HistoryItems));
        result.MedicationItems.AddRange(MergeItems(current?.MedicationItems, incoming.MedicationItems));
        result.AllergyItems.AddRange(MergeItems(current?.AllergyItems, incoming.AllergyItems));
        result.SymptomItems.AddRange(MergeItems(current?.SymptomItems, incoming.SymptomItems));

        var notes = new List<IntakeTransitionNoteDto>();
        if (current is not null)
        {
            notes.AddRange(current.Notes);
        }

        notes.AddRange(incoming.Notes);
        result.Notes.AddRange(DedupeNotes(notes));

        result.MedicalHistory ??= string.Join(Environment.NewLine, result.HistoryItems);
        result.Medications ??= string.Join(Environment.NewLine, result.MedicationItems);
        result.Allergies ??= string.Join(Environment.NewLine, result.AllergyItems);
        result.Symptoms ??= string.Join(Environment.NewLine, result.SymptomItems);

        return result;
    }

    private static IEnumerable<IntakeTransitionNoteDto> DedupeNotes(IEnumerable<IntakeTransitionNoteDto> notes)
    {
        return notes
            .Where(n => !string.IsNullOrWhiteSpace(n.Code))
            .GroupBy(n => $"{n.Code}:{n.Field}:{n.SourceMode}:{n.Message}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First());
    }

    private static List<string> MergeItems(List<string>? current, List<string> incoming)
    {
        var merged = new List<string>();
        if (current is not null)
        {
            merged.AddRange(current);
        }

        merged.AddRange(incoming);

        return merged
            .Select(NormalizeText)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()!;
    }

    private static bool HasContent(IntakeModeSnapshotDto? snapshot)
    {
        if (snapshot is null)
        {
            return false;
        }

        return snapshot.HistoryItems.Count > 0
               || snapshot.MedicationItems.Count > 0
               || snapshot.AllergyItems.Count > 0
               || snapshot.SymptomItems.Count > 0
               || !string.IsNullOrWhiteSpace(snapshot.MedicalHistory)
               || !string.IsNullOrWhiteSpace(snapshot.Medications)
               || !string.IsNullOrWhiteSpace(snapshot.Allergies)
               || !string.IsNullOrWhiteSpace(snapshot.Symptoms)
               || !string.IsNullOrWhiteSpace(snapshot.Vitals);
    }

    private static string? PreferIncoming(string? existing, string? incoming)
    {
        var normalizedIncoming = NormalizeText(incoming);
        if (!string.IsNullOrWhiteSpace(normalizedIncoming))
        {
            return normalizedIncoming;
        }

        return NormalizeText(existing);
    }

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var lines = value
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x));

        var normalized = string.Join(Environment.NewLine, lines);
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private static List<string> ToItems(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string SnapshotKey(Guid appointmentId) => $"intake:snapshot:{appointmentId:N}";

    private async Task<IntakeModeSnapshotDto?> LoadSnapshotAsync(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var json = await _cache.GetStringAsync(SnapshotKey(appointmentId), cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<IntakeModeSnapshotDto>(json, JsonOptions);
    }

    private async Task SaveSnapshotAsync(
        IntakeModeSnapshotDto snapshot,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(snapshot, JsonOptions);
        await _cache.SetStringAsync(
            SnapshotKey(snapshot.AppointmentId),
            json,
            new DistributedCacheEntryOptions { SlidingExpiration = SnapshotTtl },
            cancellationToken);

        _logger.LogInformation(
            "Stored intake mode snapshot for appointment {AppointmentId}. ActiveMode={ActiveMode}.",
            snapshot.AppointmentId,
            snapshot.ActiveMode);
    }
}
