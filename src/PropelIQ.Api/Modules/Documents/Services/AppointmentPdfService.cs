using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Documents.Entities;
using PropelIQ.Api.Modules.Documents.Models;

namespace PropelIQ.Api.Modules.Documents.Services;

public interface IAppointmentPdfService
{
    Task<GenerateAppointmentPdfResult> GenerateAndStoreAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    Task<AppointmentConfirmationDocument?> GetForPatientAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);

    Task<AppointmentConfirmationDocument?> GetOrGenerateForPatientAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default);
}

public sealed record GenerateAppointmentPdfResult(
    bool Success,
    AppointmentPdfPayload? Payload,
    byte[]? PdfBytes,
    string? Error);

public sealed class AppointmentPdfService : IAppointmentPdfService
{
    private const string PdfContentType = "application/pdf";

    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<AppointmentPdfService> _logger;

    public AppointmentPdfService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<AppointmentPdfService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task<GenerateAppointmentPdfResult> GenerateAndStoreAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var appointment = await dbContext.Appointments
            .Include(x => x.Patient)
            .Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            return new GenerateAppointmentPdfResult(false, null, null, "APPOINTMENT_NOT_FOUND");
        }

        var payload = BuildPayload(appointment, DateTime.UtcNow);

        try
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var pdfBytes = RenderPdf(payload);
            await UpsertDocumentAsync(dbContext, appointmentId, pdfBytes, payload.GeneratedAtUtc, cancellationToken);

            return new GenerateAppointmentPdfResult(true, payload, pdfBytes, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Appointment confirmation PDF rendering failed for appointment {AppointmentId}.",
                appointmentId);

            return new GenerateAppointmentPdfResult(false, null, null, ex.Message);
        }
    }

    public async Task<AppointmentConfirmationDocument?> GetForPatientAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext.Set<AppointmentConfirmationDocument>()
            .AsNoTracking()
            .Include(x => x.Appointment)
            .FirstOrDefaultAsync(
                x => x.AppointmentId == appointmentId && x.Appointment.PatientId == patientId,
                cancellationToken);
    }

    public async Task<AppointmentConfirmationDocument?> GetOrGenerateForPatientAsync(
        Guid appointmentId,
        string patientId,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetForPatientAsync(appointmentId, patientId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var appointmentBelongsToPatient = await dbContext.Appointments
            .AsNoTracking()
            .AnyAsync(
                x => x.AppointmentId == appointmentId && x.PatientId == patientId,
                cancellationToken);

        if (!appointmentBelongsToPatient)
        {
            return null;
        }

        var generateResult = await GenerateAndStoreAsync(appointmentId, cancellationToken);
        if (!generateResult.Success)
        {
            _logger.LogWarning(
                "On-demand appointment confirmation PDF generation failed for appointment {AppointmentId} and patient {PatientId}. Error={Error}",
                appointmentId,
                patientId,
                generateResult.Error ?? "UNKNOWN");

            return null;
        }

        return await GetForPatientAsync(appointmentId, patientId, cancellationToken);
    }

    private static AppointmentPdfPayload BuildPayload(Scheduling.Entities.Appointment appointment, DateTime nowUtc)
    {
        var patientName = string.Join(' ', new[]
        {
            appointment.Patient.FirstName,
            appointment.Patient.LastName,
        }.Where(x => !string.IsNullOrWhiteSpace(x))).Trim();

        var safePatientName = string.IsNullOrWhiteSpace(patientName) ? "Patient" : patientName;

        return new AppointmentPdfPayload(
            AppointmentId: appointment.AppointmentId,
            PatientName: safePatientName,
            PatientEmail: appointment.Patient.Email ?? string.Empty,
            AppointmentType: appointment.AppointmentType.ToString(),
            AppointmentStartUtc: DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc),
            AppointmentEndUtc: DateTime.SpecifyKind(appointment.Slot.EndDateTime, DateTimeKind.Utc),
            Location: "Location details provided at check-in",
            PreAppointmentInstructions: "Please arrive 15 minutes early and bring a valid ID and insurance card.",
            GeneratedAtUtc: nowUtc);
    }

    private static byte[] RenderPdf(AppointmentPdfPayload payload)
    {
        return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(style => style.FontSize(11));

                    page.Header().Column(column =>
                    {
                        column.Spacing(4);
                        column.Item().Text("PropelIQ Appointment Confirmation").Bold().FontSize(18);
                        column.Item().Text($"Generated: {payload.GeneratedAtUtc:u}");
                    });

                    page.Content().Column(column =>
                    {
                        column.Spacing(8);
                        column.Item().Text($"Appointment ID: {payload.AppointmentId}");
                        column.Item().Text($"Patient: {payload.PatientName}");
                        column.Item().Text($"Appointment type: {payload.AppointmentType}");
                        column.Item().Text($"Date/Time: {payload.AppointmentStartUtc:u} - {payload.AppointmentEndUtc:u}");
                        column.Item().Text($"Location: {payload.Location}");
                        column.Item().Text("Pre-appointment instructions:").Bold();
                        column.Item().Text(payload.PreAppointmentInstructions);
                    });
                });
            })
            .GeneratePdf();
    }

    private static async Task UpsertDocumentAsync(
        PropelIQDbContext dbContext,
        Guid appointmentId,
        byte[] pdfBytes,
        DateTime generatedAtUtc,
        CancellationToken cancellationToken)
    {
        var document = await dbContext.Set<AppointmentConfirmationDocument>()
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        var fileName = $"appointment-confirmation-{appointmentId:N}.pdf";
        var hash = Convert.ToHexString(SHA256.HashData(pdfBytes));

        if (document is null)
        {
            document = new AppointmentConfirmationDocument
            {
                DocumentId = Guid.NewGuid(),
                AppointmentId = appointmentId,
                FileName = fileName,
                ContentType = PdfContentType,
                DocumentBytes = pdfBytes,
                FileSizeBytes = pdfBytes.LongLength,
                StorageProvider = "Database",
                Sha256Hash = hash,
                GeneratedAtUtc = generatedAtUtc,
                UpdatedAtUtc = generatedAtUtc,
            };

            dbContext.Add(document);
        }
        else
        {
            document.FileName = fileName;
            document.ContentType = PdfContentType;
            document.DocumentBytes = pdfBytes;
            document.FileSizeBytes = pdfBytes.LongLength;
            document.StorageProvider = "Database";
            document.Sha256Hash = hash;
            document.GeneratedAtUtc = generatedAtUtc;
            document.UpdatedAtUtc = generatedAtUtc;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
