using Microsoft.AspNetCore.Http;

namespace PropelIQ.Api.Modules.Documents.Models;

public sealed class ClinicalDocumentUploadRequest
{
    public IReadOnlyList<IFormFile> Files { get; init; } = [];
}

public sealed record ClinicalDocumentUploadFileResult(
    string FileName,
    bool IsSuccess,
    string ProcessingStatus,
    Guid? DocumentId,
    string? Code,
    string? Message);

public sealed record ClinicalDocumentUploadResponse(
    string Code,
    string Message,
    int AcceptedCount,
    int RejectedCount,
    bool QueueBacklogDetected,
    int? EstimatedProcessingMinutes,
    string? EstimatedProcessingNotice,
    IReadOnlyList<ClinicalDocumentUploadFileResult> Files);

public sealed record ClinicalDocumentQueueEstimate(
    bool QueueBacklogDetected,
    int? EstimatedProcessingMinutes,
    string? EstimatedProcessingNotice);
