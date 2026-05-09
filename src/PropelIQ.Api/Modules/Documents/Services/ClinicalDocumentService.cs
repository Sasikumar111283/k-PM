using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.ClinicalIntelligence.Entities;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.Documents.Services;

public sealed record PatientDocumentProcessingState(
    bool ProcessingInProgress,
    bool HasCompletedDocuments);

public interface IClinicalDocumentService
{
    Task<ClinicalDocument> CreateQueuedAsync(
        Guid documentId,
        string patientId,
        string fileName,
        long fileSizeBytes,
        string storagePath,
        string uploadedBy,
        CancellationToken cancellationToken = default);

    Task<ClinicalDocument?> GetForProcessingAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task MarkCompletedAsync(
        Guid documentId,
        DateTime completedAtUtc,
        CancellationToken cancellationToken = default);

    Task MarkFailedAsync(
        Guid documentId,
        bool manualReviewRequired,
        string failureCode,
        string failureMessage,
        CancellationToken cancellationToken = default);

    Task<PatientDocumentProcessingState> GetPatientProcessingStateAsync(
        string patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the filename for display in a source citation reference.
    /// Returns null when the document has been deleted (caller should show fallback text).
    /// </summary>
    Task<string?> ResolveSourceReferenceAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentService : IClinicalDocumentService
{
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<ClinicalDocumentService> _logger;

    public ClinicalDocumentService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<ClinicalDocumentService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task<ClinicalDocument> CreateQueuedAsync(
        Guid documentId,
        string patientId,
        string fileName,
        long fileSizeBytes,
        string storagePath,
        string uploadedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var clinicalDocument = new ClinicalDocument
        {
            DocumentId = documentId,
            PatientId = patientId,
            FileName = fileName,
            FileSizeBytes = fileSizeBytes,
            StoragePath = storagePath,
            UploadedBy = uploadedBy,
            UploadedAt = DateTime.UtcNow,
            ProcessingStatus = DocumentProcessingStatus.Queued,
            ProcessingCompletedAt = null,
        };

        dbContext.ClinicalDocuments.Add(clinicalDocument);
        await dbContext.SaveChangesAsync(cancellationToken);

        return clinicalDocument;
    }

    public async Task<ClinicalDocument?> GetForProcessingAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var document = await dbContext.ClinicalDocuments
            .SingleOrDefaultAsync(row => row.DocumentId == documentId, cancellationToken);

        if (document is null)
        {
            return null;
        }

        if (document.ProcessingStatus == DocumentProcessingStatus.Completed
            || document.ProcessingStatus == DocumentProcessingStatus.Failed)
        {
            return null;
        }

        if (document.ProcessingStatus == DocumentProcessingStatus.Queued)
        {
            document.ProcessingStatus = DocumentProcessingStatus.Processing;
            document.ProcessingCompletedAt = null;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return document;
    }

    public async Task MarkCompletedAsync(
        Guid documentId,
        DateTime completedAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var document = await dbContext.ClinicalDocuments
            .SingleOrDefaultAsync(row => row.DocumentId == documentId, cancellationToken);

        if (document is null)
        {
            return;
        }

        document.ProcessingStatus = DocumentProcessingStatus.Completed;
        document.ProcessingCompletedAt = completedAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(
        Guid documentId,
        bool manualReviewRequired,
        string failureCode,
        string failureMessage,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var document = await dbContext.ClinicalDocuments
            .SingleOrDefaultAsync(row => row.DocumentId == documentId, cancellationToken);

        if (document is null)
        {
            return;
        }

        document.ProcessingStatus = DocumentProcessingStatus.Failed;
        document.ProcessingCompletedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogWarning(
            "Clinical document failed processing. DocumentId={DocumentId}, ManualReviewRequired={ManualReviewRequired}, FailureCode={FailureCode}, Message={FailureMessage}",
            documentId,
            manualReviewRequired,
            failureCode,
            failureMessage);
    }

    public async Task<PatientDocumentProcessingState> GetPatientProcessingStateAsync(
        string patientId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var statuses = await dbContext.ClinicalDocuments
            .AsNoTracking()
            .Where(row => row.PatientId == patientId)
            .Select(row => row.ProcessingStatus)
            .ToListAsync(cancellationToken);

        var processingInProgress = statuses.Any(status =>
            status == DocumentProcessingStatus.Queued || status == DocumentProcessingStatus.Processing);
        var hasCompletedDocuments = statuses.Any(status => status == DocumentProcessingStatus.Completed);

        return new PatientDocumentProcessingState(processingInProgress, hasCompletedDocuments);
    }

    public async Task<string?> ResolveSourceReferenceAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var fileName = await dbContext.ClinicalDocuments
            .AsNoTracking()
            .Where(d => d.DocumentId == documentId)
            .Select(d => d.FileName)
            .FirstOrDefaultAsync(cancellationToken);

        return fileName;
    }
}
