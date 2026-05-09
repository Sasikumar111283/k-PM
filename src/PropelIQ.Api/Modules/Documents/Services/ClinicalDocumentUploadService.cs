using System.Text;
using Hangfire;
using Microsoft.AspNetCore.Http;
using PropelIQ.Api.Modules.Documents.Jobs;
using PropelIQ.Api.Modules.Documents.Models;
using PropelIQ.Api.Modules.UserManagement.Enums;
using PropelIQ.Api.Modules.UserManagement.Models;
using PropelIQ.Api.Modules.UserManagement.Services;

namespace PropelIQ.Api.Modules.Documents.Services;

public interface IClinicalDocumentUploadService
{
    public const int MaxFilesPerRequest = 10;
    public const long MaxFileSizeBytes = 20L * 1024 * 1024;
    public const long MaxMultipartBodyLengthBytes = 220L * 1024 * 1024;

    Task<ClinicalDocumentUploadResponse> UploadAsync(
        string patientId,
        string actorUserId,
        string actorRole,
        string? sourceIpAddress,
        IReadOnlyList<IFormFile> files,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentUploadService : IClinicalDocumentUploadService
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    private readonly IClinicalDocumentStorageService _clinicalDocumentStorageService;
    private readonly IClinicalDocumentService _clinicalDocumentService;
    private readonly IClinicalDocumentQueueEstimator _clinicalDocumentQueueEstimator;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IAuditService _auditService;
    private readonly ILogger<ClinicalDocumentUploadService> _logger;

    public ClinicalDocumentUploadService(
        IClinicalDocumentStorageService clinicalDocumentStorageService,
        IClinicalDocumentService clinicalDocumentService,
        IClinicalDocumentQueueEstimator clinicalDocumentQueueEstimator,
        IBackgroundJobClient backgroundJobClient,
        IAuditService auditService,
        ILogger<ClinicalDocumentUploadService> logger)
    {
        _clinicalDocumentStorageService = clinicalDocumentStorageService;
        _clinicalDocumentService = clinicalDocumentService;
        _clinicalDocumentQueueEstimator = clinicalDocumentQueueEstimator;
        _backgroundJobClient = backgroundJobClient;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<ClinicalDocumentUploadResponse> UploadAsync(
        string patientId,
        string actorUserId,
        string actorRole,
        string? sourceIpAddress,
        IReadOnlyList<IFormFile> files,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorRole);
        ArgumentNullException.ThrowIfNull(files);

        var results = new List<ClinicalDocumentUploadFileResult>(files.Count);

        for (var index = 0; index < files.Count; index++)
        {
            var file = files[index];
            if (index >= IClinicalDocumentUploadService.MaxFilesPerRequest)
            {
                results.Add(new ClinicalDocumentUploadFileResult(
                    FileName: ResolveSafeFileName(file.FileName, index),
                    IsSuccess: false,
                    ProcessingStatus: "Rejected",
                    DocumentId: null,
                    Code: "BATCH_LIMIT_EXCEEDED",
                    Message: $"Only {IClinicalDocumentUploadService.MaxFilesPerRequest} files are allowed per upload."));
                continue;
            }

            var validationError = await ValidateFileAsync(file, cancellationToken);
            if (validationError is not null)
            {
                results.Add(new ClinicalDocumentUploadFileResult(
                    FileName: ResolveSafeFileName(file.FileName, index),
                    IsSuccess: false,
                    ProcessingStatus: "Rejected",
                    DocumentId: null,
                    Code: validationError.Value.Code,
                    Message: validationError.Value.Message));
                continue;
            }

            var documentId = Guid.NewGuid();
            var safeFileName = ResolveSafeFileName(file.FileName, index);
            string? storagePath = null;

            try
            {
                storagePath = await _clinicalDocumentStorageService.SaveAsync(
                    patientId,
                    documentId,
                    file,
                    cancellationToken);

                await _clinicalDocumentService.CreateQueuedAsync(
                    documentId,
                    patientId,
                    safeFileName,
                    file.Length,
                    storagePath,
                    actorUserId,
                    cancellationToken);

                _backgroundJobClient.Enqueue<IClinicalDocumentProcessingJob>(
                    job => job.ExecuteAsync(documentId, null, CancellationToken.None));

                await TryLogAuditAsync(
                    actorUserId,
                    actorRole,
                    documentId,
                    patientId,
                    sourceIpAddress,
                    safeFileName,
                    cancellationToken);

                results.Add(new ClinicalDocumentUploadFileResult(
                    FileName: safeFileName,
                    IsSuccess: true,
                    ProcessingStatus: "Queued",
                    DocumentId: documentId,
                    Code: "DOCUMENT_QUEUED",
                    Message: "Document uploaded and queued for processing."));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Clinical document upload failed for PatientId {PatientId}, FileName {FileName}.",
                    patientId,
                    safeFileName);

                if (!string.IsNullOrWhiteSpace(storagePath))
                {
                    await _clinicalDocumentStorageService.DeleteIfExistsAsync(storagePath, cancellationToken);
                }

                results.Add(new ClinicalDocumentUploadFileResult(
                    FileName: safeFileName,
                    IsSuccess: false,
                    ProcessingStatus: "Rejected",
                    DocumentId: null,
                    Code: "UPLOAD_PROCESSING_FAILED",
                    Message: "Upload failed before queueing. Please retry this file."));
            }
        }

        var acceptedCount = results.Count(result => result.IsSuccess);
        var rejectedCount = results.Count - acceptedCount;
        var queueEstimate = await _clinicalDocumentQueueEstimator.EstimateAsync(cancellationToken);

        var responseCode = acceptedCount > 0 ? "UPLOAD_COMPLETED" : "UPLOAD_REJECTED";
        var responseMessage = acceptedCount > 0
            ? "Upload request processed. Valid files were queued for document processing."
            : "No files were accepted. See per-file validation errors.";

        return new ClinicalDocumentUploadResponse(
            Code: responseCode,
            Message: responseMessage,
            AcceptedCount: acceptedCount,
            RejectedCount: rejectedCount,
            QueueBacklogDetected: queueEstimate.QueueBacklogDetected,
            EstimatedProcessingMinutes: queueEstimate.EstimatedProcessingMinutes,
            EstimatedProcessingNotice: queueEstimate.EstimatedProcessingNotice,
            Files: results);
    }

    private static async Task<(string Code, string Message)?> ValidateFileAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
        {
            return ("EMPTY_FILE", "File is empty.");
        }

        if (file.Length > IClinicalDocumentUploadService.MaxFileSizeBytes)
        {
            return ("FILE_TOO_LARGE", "PDF file exceeds the 20 MB limit.");
        }

        var extension = Path.GetExtension(file.FileName);
        if (!string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return ("INVALID_FILE_EXTENSION", "Only PDF files are accepted.");
        }

        if (!string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(file.ContentType))
        {
            return ("INVALID_CONTENT_TYPE", "Uploaded file content type must be application/pdf.");
        }

        if (!await HasPdfSignatureAsync(file, cancellationToken))
        {
            return ("INVALID_FILE_SIGNATURE", "The file content does not match PDF signature checks.");
        }

        return null;
    }

    private static async Task<bool> HasPdfSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var signatureBuffer = new byte[PdfSignature.Length];
        var read = await stream.ReadAsync(signatureBuffer, cancellationToken);

        if (read < PdfSignature.Length)
        {
            return false;
        }

        return signatureBuffer.SequenceEqual(PdfSignature);
    }

    private static string ResolveSafeFileName(string? originalFileName, int index)
    {
        var safeFileName = Path.GetFileName(originalFileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            return $"clinical-document-{index + 1}.pdf";
        }

        return safeFileName;
    }

    private async Task TryLogAuditAsync(
        string actorUserId,
        string actorRole,
        Guid documentId,
        string patientId,
        string? sourceIpAddress,
        string fileName,
        CancellationToken cancellationToken)
    {
        try
        {
            await _auditService.LogAsync(
                new AuditLogRequest(
                    ActorUserId: actorUserId,
                    ActorRole: actorRole,
                    Action: AuditAction.Create,
                    EntityType: "ClinicalDocument",
                    EntityId: documentId.ToString(),
                    SourceIPAddress: string.IsNullOrWhiteSpace(sourceIpAddress) ? "unknown" : sourceIpAddress,
                    AdditionalContext: $"UPLOAD patient={patientId};file={fileName};status=Queued"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Audit log write failed for ClinicalDocument upload. DocumentId={DocumentId}.",
                documentId);
        }
    }
}
