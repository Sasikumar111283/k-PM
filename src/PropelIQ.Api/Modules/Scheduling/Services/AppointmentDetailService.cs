using Microsoft.EntityFrameworkCore;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Insurance.Models;
using PropelIQ.Api.Modules.Scheduling.Enums;
using PropelIQ.Api.Modules.Scheduling.Models;

namespace PropelIQ.Api.Modules.Scheduling.Services;

public interface IAppointmentDetailService
{
    Task<AppointmentDetailResponse?> GetForStaffAsync(Guid appointmentId, CancellationToken cancellationToken = default);
}

public sealed class AppointmentDetailService : IAppointmentDetailService
{
    private readonly PropelIQDbContext _dbContext;

    public AppointmentDetailService(PropelIQDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AppointmentDetailResponse?> GetForStaffAsync(Guid appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Slot)
            .FirstOrDefaultAsync(x => x.AppointmentId == appointmentId, cancellationToken);

        if (appointment is null)
        {
            return null;
        }

        var insuranceStatus = NormalizeInsuranceStatus(appointment.InsurancePreCheckResult);
        var riskDetail = BuildRiskDetail(appointment.NoShowRiskLevel);

        return new AppointmentDetailResponse(
            AppointmentId: appointment.AppointmentId,
            PatientId: appointment.PatientId,
            SlotId: appointment.SlotId,
            SlotStartDateTimeUtc: DateTime.SpecifyKind(appointment.Slot.StartDateTime, DateTimeKind.Utc),
            SlotEndDateTimeUtc: DateTime.SpecifyKind(appointment.Slot.EndDateTime, DateTimeKind.Utc),
            AppointmentType: appointment.AppointmentType.ToString(),
            Status: appointment.Status.ToString(),
            Insurance: new AppointmentInsuranceDetailResponse(
                Status: insuranceStatus,
                Disclaimer: InsurancePreCheckDisclaimers.SoftCheckOnly,
                IsSoftCheckOnly: true),
            Risk: riskDetail);
    }

    private static string NormalizeInsuranceStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return InsurancePreCheckStatus.NotProvided.ToStatusLabel();
        }

        return status.Trim() switch
        {
            "Verified" => InsurancePreCheckStatus.Verified.ToStatusLabel(),
            "Unverified" => InsurancePreCheckStatus.Unverified.ToStatusLabel(),
            "NotFound" => InsurancePreCheckStatus.NotFound.ToStatusLabel(),
            "Not Found" => InsurancePreCheckStatus.NotFound.ToStatusLabel(),
            "NotProvided" => InsurancePreCheckStatus.NotProvided.ToStatusLabel(),
            "Not Provided" => InsurancePreCheckStatus.NotProvided.ToStatusLabel(),
            "CheckUnavailable" => InsurancePreCheckStatus.CheckUnavailable.ToStatusLabel(),
            "Check Unavailable" => InsurancePreCheckStatus.CheckUnavailable.ToStatusLabel(),
            _ => status.Trim(),
        };
    }

    private static AppointmentRiskDetailResponse BuildRiskDetail(NoShowRiskLevel? riskLevel)
    {
        return riskLevel switch
        {
            NoShowRiskLevel.High => new AppointmentRiskDetailResponse(
                Level: "High",
                Label: "High Risk",
                Icon: "warning",
                Tone: "danger"),
            NoShowRiskLevel.Medium => new AppointmentRiskDetailResponse(
                Level: "Medium",
                Label: "Medium Risk",
                Icon: "dot",
                Tone: "warning"),
            NoShowRiskLevel.Low => new AppointmentRiskDetailResponse(
                Level: "Low",
                Label: "Low Risk",
                Icon: "check",
                Tone: "success"),
            _ => new AppointmentRiskDetailResponse(
                Level: "Pending",
                Label: "Pending",
                Icon: "clock",
                Tone: "neutral"),
        };
    }
}