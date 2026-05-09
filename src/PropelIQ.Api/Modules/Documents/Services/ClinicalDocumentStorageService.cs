using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;

namespace PropelIQ.Api.Modules.Documents.Services;

public interface IClinicalDocumentStorageService
{
    Task<string> SaveAsync(
        string patientId,
        Guid documentId,
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task DeleteIfExistsAsync(string relativeStoragePath, CancellationToken cancellationToken = default);
}

public sealed class ClinicalDocumentStorageService : IClinicalDocumentStorageService
{
    private readonly IWebHostEnvironment _webHostEnvironment;

    public ClinicalDocumentStorageService(IWebHostEnvironment webHostEnvironment)
    {
        _webHostEnvironment = webHostEnvironment;
    }

    public async Task<string> SaveAsync(
        string patientId,
        Guid documentId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(patientId);
        ArgumentNullException.ThrowIfNull(file);

        var rootDirectory = Path.Combine(_webHostEnvironment.ContentRootPath, "storage", "clinical-documents");
        var patientDirectory = Path.Combine(rootDirectory, patientId);
        Directory.CreateDirectory(patientDirectory);

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            extension = ".pdf";
        }

        var finalFileName = $"{documentId:N}{extension.ToLowerInvariant()}";
        var finalPath = Path.Combine(patientDirectory, finalFileName);
        var tempPath = Path.Combine(patientDirectory, $"{documentId:N}.tmp");

        try
        {
            await using (var writeStream = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await file.CopyToAsync(writeStream, cancellationToken);
                await writeStream.FlushAsync(cancellationToken);

                if (writeStream.Length != file.Length)
                {
                    throw new IOException("Incomplete upload stream detected while persisting document.");
                }
            }

            File.Move(tempPath, finalPath, overwrite: false);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }

            if (File.Exists(finalPath))
            {
                File.Delete(finalPath);
            }

            throw;
        }

        return Path.Combine("storage", "clinical-documents", patientId, finalFileName)
            .Replace('\\', '/');
    }

    public Task DeleteIfExistsAsync(string relativeStoragePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativeStoragePath);

        var safeRelativePath = relativeStoragePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_webHostEnvironment.ContentRootPath, safeRelativePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
}
