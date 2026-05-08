namespace PropelIQ.Api.Modules.Documents.Models;

public sealed record AppointmentPdfPayload(
    Guid AppointmentId,
    string PatientName,
    string PatientEmail,
    string AppointmentType,
    DateTime AppointmentStartUtc,
    DateTime AppointmentEndUtc,
    string Location,
    string PreAppointmentInstructions,
    DateTime GeneratedAtUtc);
