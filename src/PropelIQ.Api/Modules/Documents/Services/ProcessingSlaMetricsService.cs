namespace PropelIQ.Api.Modules.Documents.Services;

public interface IProcessingSlaMetricsService
{
    void RecordCompletion(
        Guid documentId,
        string patientId,
        DateTime uploadedAtUtc,
        DateTime completedAtUtc,
        int persistedDataPointCount,
        int sidecarProcessingTimeMs,
        string extractionMethod);
}

public sealed class ProcessingSlaMetricsService : IProcessingSlaMetricsService
{
    private static readonly TimeSpan TargetWindow = TimeSpan.FromMinutes(10);
    private readonly ILogger<ProcessingSlaMetricsService> _logger;

    public ProcessingSlaMetricsService(ILogger<ProcessingSlaMetricsService> logger)
    {
        _logger = logger;
    }

    public void RecordCompletion(
        Guid documentId,
        string patientId,
        DateTime uploadedAtUtc,
        DateTime completedAtUtc,
        int persistedDataPointCount,
        int sidecarProcessingTimeMs,
        string extractionMethod)
    {
        var elapsed = completedAtUtc - uploadedAtUtc;
        var slaMet = elapsed <= TargetWindow;

        _logger.LogInformation(
            "Document processing completed. DocumentId={DocumentId}, PatientId={PatientId}, ElapsedMs={ElapsedMs}, SidecarMs={SidecarMs}, DataPoints={DataPoints}, ExtractionMethod={ExtractionMethod}, SlaMet={SlaMet}",
            documentId,
            patientId,
            (long)elapsed.TotalMilliseconds,
            sidecarProcessingTimeMs,
            persistedDataPointCount,
            extractionMethod,
            slaMet);

        if (!slaMet)
        {
            _logger.LogWarning(
                "Document processing exceeded 10-minute SLA window. DocumentId={DocumentId}, ElapsedSeconds={ElapsedSeconds}",
                documentId,
                (long)elapsed.TotalSeconds);
        }
    }
}
