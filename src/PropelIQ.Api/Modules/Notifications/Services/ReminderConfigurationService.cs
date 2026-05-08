using Microsoft.EntityFrameworkCore;
using Npgsql;
using PropelIQ.Api.Infrastructure.Data;
using PropelIQ.Api.Modules.Notifications.Entities;
using PropelIQ.Api.Modules.Notifications.Enums;
using PropelIQ.Api.Modules.Notifications.Models;
using PropelIQ.Api.Modules.Scheduling.Enums;

namespace PropelIQ.Api.Modules.Notifications.Services;

public interface IReminderConfigurationService
{
    Task<IReadOnlyList<ReminderConfigurationGroupResponse>> GetGroupedAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReminderTokenDefinition>> GetTokenCatalogAsync(CancellationToken cancellationToken = default);

    Task<ReminderConfigurationMutationResult> CreateAsync(
        ReminderConfigurationCreateRequest request,
        CancellationToken cancellationToken = default);

    Task<ReminderConfigurationMutationResult> UpdateAsync(
        Guid configId,
        ReminderConfigurationUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<ReminderConfigurationMutationResult> DeleteAsync(
        Guid configId,
        CancellationToken cancellationToken = default);
}

public sealed class ReminderConfigurationService : IReminderConfigurationService
{
    private static readonly ReminderConfigurationFallbackResponse[] DefaultFallbacks =
    [
        new ReminderConfigurationFallbackResponse(72, NotificationChannel.Email, "SystemDefault"),
        new ReminderConfigurationFallbackResponse(24, NotificationChannel.Email, "SystemDefault"),
    ];

    private readonly PropelIQDbContext _dbContext;
    private readonly ILogger<ReminderConfigurationService> _logger;

    public ReminderConfigurationService(
        PropelIQDbContext dbContext,
        ILogger<ReminderConfigurationService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ReminderConfigurationGroupResponse>> GetGroupedAsync(CancellationToken cancellationToken = default)
    {
        var configs = await _dbContext.ReminderConfigurations
            .AsNoTracking()
            .OrderBy(x => x.AppointmentType)
            .ThenByDescending(x => x.ReminderIntervalHours)
            .ThenBy(x => x.Channel)
            .ToListAsync(cancellationToken);

        var byType = configs
            .GroupBy(x => x.AppointmentType)
            .ToDictionary(x => x.Key, x => x.ToList());

        var groups = new List<ReminderConfigurationGroupResponse>();

        foreach (var appointmentType in Enum.GetValues<AppointmentType>())
        {
            byType.TryGetValue(appointmentType, out var configured);
            var resolved = configured ?? [];
            var hasActiveCustom = resolved.Any(x => x.IsActive);

            groups.Add(new ReminderConfigurationGroupResponse(
                AppointmentType: appointmentType,
                UsingSystemFallback: !hasActiveCustom,
                Configurations: resolved.Select(MapToItem).ToList(),
                EffectiveFallbacks: hasActiveCustom ? [] : DefaultFallbacks));
        }

        return groups;
    }

    public Task<IReadOnlyList<ReminderTokenDefinition>> GetTokenCatalogAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ReminderTokenDefinition> tokens = ReminderTokenCatalog.GetDefinitions();
        return Task.FromResult(tokens);
    }

    public async Task<ReminderConfigurationMutationResult> CreateAsync(
        ReminderConfigurationCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateChannel(request.Channel);
        if (validationError is not null)
        {
            return validationError;
        }

        var entity = new ReminderConfiguration
        {
            ConfigId = Guid.NewGuid(),
            AppointmentType = request.AppointmentType,
            ReminderIntervalHours = request.ReminderIntervalHours,
            Channel = request.Channel,
            MessageTemplate = request.MessageTemplate.Trim(),
            IsActive = request.IsActive,
        };

        _dbContext.ReminderConfigurations.Add(entity);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            return new ReminderConfigurationMutationResult(
                Status: ReminderConfigurationMutationStatus.Conflict,
                Code: "REMINDER_CONFIGURATION_CONFLICT",
                Message: "A configuration already exists for this appointment type, interval, and channel.",
                Configuration: null,
                AppointmentType: request.AppointmentType,
                UsingSystemFallback: await IsUsingFallbackAsync(request.AppointmentType, cancellationToken));
        }

        return new ReminderConfigurationMutationResult(
            Status: ReminderConfigurationMutationStatus.Success,
            Code: "REMINDER_CONFIGURATION_CREATED",
            Message: "Reminder configuration saved.",
            Configuration: MapToItem(entity),
            AppointmentType: entity.AppointmentType,
            UsingSystemFallback: await IsUsingFallbackAsync(entity.AppointmentType, cancellationToken));
    }

    public async Task<ReminderConfigurationMutationResult> UpdateAsync(
        Guid configId,
        ReminderConfigurationUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateChannel(request.Channel);
        if (validationError is not null)
        {
            return validationError;
        }

        var entity = await _dbContext.ReminderConfigurations
            .FirstOrDefaultAsync(x => x.ConfigId == configId, cancellationToken);

        if (entity is null)
        {
            return new ReminderConfigurationMutationResult(
                Status: ReminderConfigurationMutationStatus.NotFound,
                Code: "REMINDER_CONFIGURATION_NOT_FOUND",
                Message: "Reminder configuration was not found.",
                Configuration: null,
                AppointmentType: null,
                UsingSystemFallback: false);
        }

        entity.ReminderIntervalHours = request.ReminderIntervalHours;
        entity.Channel = request.Channel;
        entity.MessageTemplate = request.MessageTemplate.Trim();
        entity.IsActive = request.IsActive;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            return new ReminderConfigurationMutationResult(
                Status: ReminderConfigurationMutationStatus.Conflict,
                Code: "REMINDER_CONFIGURATION_CONFLICT",
                Message: "A configuration already exists for this appointment type, interval, and channel.",
                Configuration: null,
                AppointmentType: entity.AppointmentType,
                UsingSystemFallback: await IsUsingFallbackAsync(entity.AppointmentType, cancellationToken));
        }

        return new ReminderConfigurationMutationResult(
            Status: ReminderConfigurationMutationStatus.Success,
            Code: "REMINDER_CONFIGURATION_UPDATED",
            Message: "Reminder configuration updated.",
            Configuration: MapToItem(entity),
            AppointmentType: entity.AppointmentType,
            UsingSystemFallback: await IsUsingFallbackAsync(entity.AppointmentType, cancellationToken));
    }

    public async Task<ReminderConfigurationMutationResult> DeleteAsync(
        Guid configId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.ReminderConfigurations
            .FirstOrDefaultAsync(x => x.ConfigId == configId, cancellationToken);

        if (entity is null)
        {
            return new ReminderConfigurationMutationResult(
                Status: ReminderConfigurationMutationStatus.NotFound,
                Code: "REMINDER_CONFIGURATION_NOT_FOUND",
                Message: "Reminder configuration was not found.",
                Configuration: null,
                AppointmentType: null,
                UsingSystemFallback: false);
        }

        var appointmentType = entity.AppointmentType;

        _dbContext.ReminderConfigurations.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var usingFallback = await IsUsingFallbackAsync(appointmentType, cancellationToken);
        if (usingFallback)
        {
            _logger.LogInformation(
                "No custom reminder configuration remains for {AppointmentType}. Default fallback remains active.",
                appointmentType);
        }

        return new ReminderConfigurationMutationResult(
            Status: ReminderConfigurationMutationStatus.Success,
            Code: "REMINDER_CONFIGURATION_DELETED",
            Message: "Reminder configuration removed.",
            Configuration: null,
            AppointmentType: appointmentType,
            UsingSystemFallback: usingFallback);
    }

    private static ReminderConfigurationItemResponse MapToItem(ReminderConfiguration entity)
        => new(
            ConfigId: entity.ConfigId,
            AppointmentType: entity.AppointmentType,
            ReminderIntervalHours: entity.ReminderIntervalHours,
            Channel: entity.Channel,
            MessageTemplate: entity.MessageTemplate,
            IsActive: entity.IsActive);

    private static ReminderConfigurationMutationResult? ValidateChannel(NotificationChannel channel)
    {
        if (channel is NotificationChannel.Email or NotificationChannel.SMS)
        {
            return null;
        }

        return new ReminderConfigurationMutationResult(
            Status: ReminderConfigurationMutationStatus.ValidationFailed,
            Code: "REMINDER_CONFIGURATION_CHANNEL_INVALID",
            Message: "Reminder channel must be Email or SMS.",
            Configuration: null,
            AppointmentType: null,
            UsingSystemFallback: false);
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException pgEx
            && pgEx.SqlState == PostgresErrorCodes.UniqueViolation;
    }

    private async Task<bool> IsUsingFallbackAsync(AppointmentType appointmentType, CancellationToken cancellationToken)
    {
        var hasActiveCustom = await _dbContext.ReminderConfigurations
            .AsNoTracking()
            .AnyAsync(x => x.AppointmentType == appointmentType && x.IsActive, cancellationToken);

        return !hasActiveCustom;
    }
}
