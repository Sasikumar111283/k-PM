using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Intake.Models;
using PropelIQ.Api.Modules.Scheduling.Services;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// Orchestrates the full confirmation-first conversational intake lifecycle.
/// Session state is stored in Redis with a 30-minute sliding TTL to avoid long-lived DB staging rows.
/// </summary>
public sealed class ConversationalIntakeService : IConversationalIntakeService
{
    private static readonly TimeSpan SessionTtl = TimeSpan.FromMinutes(30);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly IDistributedCache _cache;
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly IIntakeRecordService _intakeRecordService;
    private readonly INoShowRiskOrchestrator _riskOrchestrator;
    private readonly IAuditService _auditService;
    private readonly IAiSidecarClient _aiSidecarClient;
    private readonly ILogger<ConversationalIntakeService> _logger;

    public ConversationalIntakeService(
        IDistributedCache cache,
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        IIntakeRecordService intakeRecordService,
        INoShowRiskOrchestrator riskOrchestrator,
        IAuditService auditService,
        IAiSidecarClient aiSidecarClient,
        ILogger<ConversationalIntakeService> logger)
    {
        _cache = cache;
        _dbContextFactory = dbContextFactory;
        _intakeRecordService = intakeRecordService;
        _riskOrchestrator = riskOrchestrator;
        _auditService = auditService;
        _aiSidecarClient = aiSidecarClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ConversationalIntakeSessionDto> StageAsync(
        Guid appointmentId,
        string patientId,
        StageIntakeRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var session = new ConversationalIntakeSessionDto
        {
            AppointmentId = appointmentId,
            Status = "staging",
        };

        MapCandidates(session.Symptoms, request.Symptoms, "symptom");
        MapCandidates(session.Medications, request.Medications, "medication");
        MapCandidates(session.Allergies, request.Allergies, "allergy");
        MapCandidates(session.History, request.History, "history");

        await SaveSessionAsync(appointmentId, session, cancellationToken);

        _logger.LogInformation(
            "Intake session staged for appointment {AppointmentId}. " +
            "Symptoms={S}, Medications={M}, Allergies={A}, History={H}.",
            appointmentId,
            session.Symptoms.Count, session.Medications.Count,
            session.Allergies.Count, session.History.Count);

        return session;
    }

    /// <inheritdoc />
    public async Task<ConversationalIntakeSessionDto?> GetSessionAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);
        return await LoadSessionAsync(appointmentId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ConversationalIntakeSessionDto> ApplyDecisionsAsync(
        Guid appointmentId,
        string patientId,
        ConfirmItemsRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var session = await LoadSessionAsync(appointmentId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"No active intake session found for appointment {appointmentId}.");

        if (session.Status is "submitted" or "manual_fallback")
        {
            throw new InvalidOperationException(
                $"Intake session is in terminal state '{session.Status}' and cannot be modified.");
        }

        foreach (var decision in request.Decisions)
        {
            var items = decision.Category.ToLowerInvariant() switch
            {
                "symptoms" => session.Symptoms,
                "medications" => session.Medications,
                "allergies" => session.Allergies,
                "history" => session.History,
                _ => null,
            };

            if (items is null) continue;

            var item = items.FirstOrDefault(x => x.ItemKey == decision.ItemKey);
            if (item is null) continue;

            item.IsAccepted = decision.IsAccepted;

            // AC-3: corrections only apply when the patient accepts the item
            item.CorrectedValue = decision.IsAccepted && !string.IsNullOrWhiteSpace(decision.CorrectedValue)
                ? decision.CorrectedValue.Trim()
                : null;
        }

        session.Status = "confirming";
        await SaveSessionAsync(appointmentId, session, cancellationToken);

        return session;
    }

    /// <inheritdoc />
    public async Task<IntakeSubmitResult> SubmitAsync(
        Guid appointmentId,
        string patientId,
        string? sourceIpAddress,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var session = await LoadSessionAsync(appointmentId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"No active intake session found for appointment {appointmentId}.");

        if (session.Status == "manual_fallback")
        {
            throw new InvalidOperationException(
                "Cannot submit AI intake for a session that has been switched to manual mode.");
        }

        var wasAlreadyConfirmed = session.Status == "submitted";

        // AC-3: collect only accepted items; resolve corrected value where supplied
        var symptoms = ResolveAccepted(session.Symptoms);
        var medications = ResolveAccepted(session.Medications);
        var allergies = ResolveAccepted(session.Allergies);
        var history = ResolveAccepted(session.History);

        // Idempotent persist — returns existing IntakeId on retry (AC-4, AC-7)
        var intakeId = await _intakeRecordService.PersistAiConfirmedAsync(
            appointmentId, symptoms, medications, allergies, history, cancellationToken);

        await LogAuditAsync(patientId, intakeId, appointmentId, sourceIpAddress, cancellationToken);

        if (!wasAlreadyConfirmed)
        {
            session.Status = "submitted";
            await SaveSessionAsync(appointmentId, session, cancellationToken);

            // AC-4: trigger risk re-score after confirmed intake submission
            await _riskOrchestrator.TriggerAssessmentAfterIntakeCompletionAsync(
                appointmentId, cancellationToken);
        }

        return new IntakeSubmitResult(intakeId, wasAlreadyConfirmed);
    }

    /// <inheritdoc />
    public async Task<ConversationalIntakeSessionDto?> SwitchToManualAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var session = await LoadSessionAsync(appointmentId, cancellationToken);
        if (session is null) return null;

        if (session.Status == "submitted")
        {
            throw new InvalidOperationException(
                "Intake is already submitted and cannot be switched to manual mode.");
        }

        session.Status = "manual_fallback";
        await SaveSessionAsync(appointmentId, session, cancellationToken);

        _logger.LogInformation(
            "Intake session for appointment {AppointmentId} switched to manual fallback by patient {PatientId}.",
            appointmentId, patientId);

        return session;
    }

    /// <inheritdoc />
    public async Task<ExtractConversationResponse> ExtractAndStageAsync(
        Guid appointmentId,
        string patientId,
        ExtractConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var conversationId = request.ConversationId ?? Guid.NewGuid().ToString("N");

        var sidecarResult = await _aiSidecarClient.ExtractAsync(
            appointmentId.ToString(), conversationId, request.PatientMessages, cancellationToken);

        var fallbackMessage = sidecarResult.Status switch
        {
            "timeout" => "The AI assistant took too long to respond. You can try again or switch to the manual form.",
            "ai_unavailable" => "The AI assistant is temporarily unavailable. Please use the manual form to complete your intake.",
            "needs_rephrase" => sidecarResult.Message ?? "I had trouble understanding some of your responses. Could you rephrase?",
            "manual_fallback" => sidecarResult.Message ?? "I wasn't able to extract your intake information. Please switch to the manual form.",
            _ => sidecarResult.Message ?? string.Empty,
        };

        if (sidecarResult.Status != "ok" || sidecarResult.Suggestions is null)
        {
            _logger.LogWarning(
                "AI extraction returned non-ok status {Status} for appointment {AppointmentId}.",
                sidecarResult.Status, appointmentId);

            return new ExtractConversationResponse
            {
                Status = sidecarResult.Status,
                Message = fallbackMessage,
                ShowManualFormCta = sidecarResult.ManualFormCta,
                Session = null,
            };
        }

        // Map sidecar items to the staging request format
        var stageRequest = new StageIntakeRequest
        {
            Symptoms = sidecarResult.Suggestions.Symptoms
                .Select(x => new IntakeCandidateItem { Value = x.Value, Confidence = x.Confidence, SourceExcerpt = x.SourceExcerpt })
                .ToList(),
            Medications = sidecarResult.Suggestions.Medications
                .Select(x => new IntakeCandidateItem { Value = x.Value, Confidence = x.Confidence, SourceExcerpt = x.SourceExcerpt })
                .ToList(),
            Allergies = sidecarResult.Suggestions.Allergies
                .Select(x => new IntakeCandidateItem { Value = x.Value, Confidence = x.Confidence, SourceExcerpt = x.SourceExcerpt })
                .ToList(),
            History = sidecarResult.Suggestions.History
                .Select(x => new IntakeCandidateItem { Value = x.Value, Confidence = x.Confidence, SourceExcerpt = x.SourceExcerpt })
                .ToList(),
        };

        var session = await StageAsync(appointmentId, patientId, stageRequest, cancellationToken);

        var successMessage = sidecarResult.Message
            ?? "I've captured the following from our conversation. Please review each item and confirm or correct it before submitting.";

        return new ExtractConversationResponse
        {
            Status = "ok",
            Message = successMessage,
            ShowManualFormCta = false,
            Session = session,
        };
    }

    /// <inheritdoc />
    public async Task<IntakeModeSnapshotDto> ExportConfirmedSnapshotAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await ValidateOwnershipAsync(appointmentId, patientId, cancellationToken);

        var session = await LoadSessionAsync(appointmentId, cancellationToken);
        if (session is null)
        {
            return new IntakeModeSnapshotDto
            {
                AppointmentId = appointmentId,
                ActiveMode = "conversational",
                LastUpdatedAtUtc = DateTime.UtcNow,
            };
        }

        var symptoms = ResolveAccepted(session.Symptoms).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var medications = ResolveAccepted(session.Medications).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var allergies = ResolveAccepted(session.Allergies).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var history = ResolveAccepted(session.History).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        return new IntakeModeSnapshotDto
        {
            AppointmentId = appointmentId,
            ActiveMode = "conversational",
            LastUpdatedAtUtc = DateTime.UtcNow,
            Symptoms = symptoms.Count > 0 ? string.Join(Environment.NewLine, symptoms) : null,
            Medications = medications.Count > 0 ? string.Join(Environment.NewLine, medications) : null,
            Allergies = allergies.Count > 0 ? string.Join(Environment.NewLine, allergies) : null,
            MedicalHistory = history.Count > 0 ? string.Join(Environment.NewLine, history) : null,
            SymptomItems = symptoms,
            MedicationItems = medications,
            AllergyItems = allergies,
            HistoryItems = history,
        };
    }

    // -- private helpers --

    private async Task ValidateOwnershipAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException($"Appointment {appointmentId} was not found.");

        if (appointment.PatientId != patientId)
            throw new UnauthorizedAccessException(
                $"Patient is not authorised to access intake for appointment {appointmentId}.");
    }

    private async Task LogAuditAsync(
        string patientId,
        Guid intakeId,
        Guid appointmentId,
        string? sourceIpAddress,
        CancellationToken cancellationToken)
    {
        try
        {
            await _auditService.LogAsync(
                new AuditLogRequest(
                    ActorUserId: patientId,
                    ActorRole: "Patient",
                    Action: AuditAction.Create,
                    EntityType: "IntakeRecord",
                    EntityId: intakeId.ToString(),
                    SourceIPAddress: string.IsNullOrWhiteSpace(sourceIpAddress) ? "unknown" : sourceIpAddress,
                    AdditionalContext: $"AI_INTAKE_CONFIRMED appointment={appointmentId}"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Audit log write failed for AI intake submission. IntakeId={IntakeId}, AppointmentId={AppointmentId}.",
                intakeId, appointmentId);
        }
    }

    private static IReadOnlyList<string> ResolveAccepted(IEnumerable<ConfirmedIntakeItemDto> items)
        => items
            .Where(x => x.IsAccepted)
            .Select(x => !string.IsNullOrWhiteSpace(x.CorrectedValue) ? x.CorrectedValue : x.OriginalValue)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .ToList()
            .AsReadOnly();

    private static void MapCandidates(
        List<ConfirmedIntakeItemDto> target,
        IEnumerable<IntakeCandidateItem> candidates,
        string prefix)
    {
        var index = 0;
        foreach (var candidate in candidates)
        {
            target.Add(new ConfirmedIntakeItemDto
            {
                ItemKey = $"{prefix}_{index++}",
                OriginalValue = candidate.Value,
                Confidence = candidate.Confidence,
                SourceExcerpt = candidate.SourceExcerpt,
            });
        }
    }

    private static string SessionKey(Guid appointmentId) => $"intake:session:{appointmentId:N}";

    private async Task<ConversationalIntakeSessionDto?> LoadSessionAsync(
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var json = await _cache.GetStringAsync(SessionKey(appointmentId), cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<ConversationalIntakeSessionDto>(json, JsonOptions);
    }

    private async Task SaveSessionAsync(
        Guid appointmentId,
        ConversationalIntakeSessionDto session,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(session, JsonOptions);
        await _cache.SetStringAsync(
            SessionKey(appointmentId),
            json,
            new DistributedCacheEntryOptions { SlidingExpiration = SessionTtl },
            cancellationToken);
    }
}
