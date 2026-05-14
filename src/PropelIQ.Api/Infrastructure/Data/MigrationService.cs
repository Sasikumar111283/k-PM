using Microsoft.EntityFrameworkCore;

namespace PropelIQ.Api.Infrastructure.Data;

/// <summary>
/// Hosted service that applies all pending EF Core migrations at startup (AC-1, TR-014).
/// Runs before the HTTP server begins accepting requests, ensuring the schema is always
/// consistent with the current model snapshot.
/// On failure, re-throws to halt startup — prevents the application from serving requests
/// against a stale or partially-migrated schema (fail-fast, edge case requirement).
/// </summary>
public class MigrationService : IHostedService
{
    private const string EnsureAppointmentBookingColumnsSql = """
        ALTER TABLE IF EXISTS "Appointments"
        ADD COLUMN IF NOT EXISTS "ArrivedAt" timestamp with time zone NULL;

        ALTER TABLE IF EXISTS "Appointments"
        ADD COLUMN IF NOT EXISTS "LateArrivalNote" text NULL;

        ALTER TABLE IF EXISTS "Appointments"
        ADD COLUMN IF NOT EXISTS "NoShowRiskLevel" integer NULL;

        ALTER TABLE IF EXISTS "Appointments"
        ADD COLUMN IF NOT EXISTS "NoShowRiskScore" numeric(5,4) NULL;

        ALTER TABLE IF EXISTS "Appointments"
        ADD COLUMN IF NOT EXISTS "IsNewPatient" boolean NOT NULL DEFAULT FALSE;
        """;

    private const string EnsureAppointmentArrivedAtIndexSql = """
        CREATE INDEX IF NOT EXISTS "IX_Appointments_Status_ArrivedAt"
        ON "Appointments" ("Status", "ArrivedAt");
        """;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MigrationService> _logger;

    public MigrationService(IServiceScopeFactory scopeFactory, ILogger<MigrationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PropelIQDbContext>();

        try
        {
            // Guard against drift where EF history reports up-to-date but a critical column is missing.
            await db.Database.ExecuteSqlRawAsync(EnsureAppointmentBookingColumnsSql, cancellationToken);
            await db.Database.ExecuteSqlRawAsync(EnsureAppointmentArrivedAtIndexSql, cancellationToken);

            var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

            if (pending.Count == 0)
            {
                _logger.LogInformation("EF Core migrations: schema is up to date. No pending migrations.");
                return;
            }

            _logger.LogInformation(
                "EF Core migrations: applying {Count} pending migration(s): {Names}",
                pending.Count,
                string.Join(", ", pending));

            await db.Database.MigrateAsync(cancellationToken);

            _logger.LogInformation("EF Core migrations: all pending migrations applied successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EF Core migrations: migration failed. Application startup is aborted.");
            throw; // Fail-fast: re-throw to halt the host before HTTP traffic is served
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
