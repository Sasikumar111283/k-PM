using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinIQ.Server.Data;

/// <summary>
/// Design-time factory used exclusively by EF Core CLI tools (dotnet ef migrations add,
/// dotnet ef database update, dotnet ef migrations script).
///
/// This factory is NOT registered in the DI container and is never called at runtime.
/// It exists solely because Program.cs has startup dependencies (JWT_SECRET, DATABASE_URL)
/// that are not available during design-time tool invocation.
///
/// Connection string: read from the DESIGN_TIME_DB environment variable if set,
/// otherwise falls back to a localhost development default that never contains secrets.
/// The fallback string is safe for local development only — never used in CI or production.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("DESIGN_TIME_DB")
            ?? "Host=localhost;Port=5432;Database=cliniq_dev;Username=cliniq_app;Password=dev_only";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
