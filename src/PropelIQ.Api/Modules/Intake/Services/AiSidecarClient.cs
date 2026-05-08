using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PropelIQ.Api.Modules.Intake.Services;

/// <summary>
/// HTTP client for the internal FastAPI AI sidecar.
/// Named HttpClient "AiSidecar" — registered via IntakeModule.
/// Never exposes raw exceptions to callers; returns structured fallback payloads.
/// </summary>
public sealed class AiSidecarClient : IAiSidecarClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AiSidecarClient> _logger;

    public AiSidecarClient(IHttpClientFactory httpClientFactory, ILogger<AiSidecarClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<SidecarExtractionResult> ExtractAsync(
        string appointmentId,
        string conversationId,
        IReadOnlyList<string> patientMessages,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var requestBody = new
            {
                appointment_id = appointmentId,
                conversation_id = conversationId,
                patient_messages = patientMessages,
            };

            using var content = new StringContent(
                JsonSerializer.Serialize(requestBody, JsonOptions),
                Encoding.UTF8,
                "application/json");

            var client = _httpClientFactory.CreateClient("AiSidecar");
            using var response = await client.PostAsync(
                "/api/v1/intake/conversational-extraction", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "AI sidecar returned non-success status {Status} for appointment {AppointmentId}.",
                    response.StatusCode, appointmentId);

                return new SidecarExtractionResult { Status = "ai_unavailable", ManualFormCta = true };
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<SidecarExtractionResult>(json, JsonOptions);

            return result ?? new SidecarExtractionResult { Status = "ai_unavailable", ManualFormCta = true };
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning(
                "AI sidecar timed out for appointment {AppointmentId}.", appointmentId);
            return new SidecarExtractionResult { Status = "timeout", ManualFormCta = true };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                ex, "AI sidecar unreachable for appointment {AppointmentId}.", appointmentId);
            return new SidecarExtractionResult { Status = "ai_unavailable", ManualFormCta = true };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "Unexpected error calling AI sidecar for appointment {AppointmentId}.", appointmentId);
            return new SidecarExtractionResult { Status = "ai_unavailable", ManualFormCta = true };
        }
    }
}
