using Microsoft.EntityFrameworkCore.Migrations;

namespace ClinIQ.Server.Data.Seeds;

/// <summary>
/// Idempotent seed helper that inserts the three ClinIQ RBAC roles into
/// <c>AspNetRoles</c> as part of the InitialAuthSchema migration.
///
/// Called from <c>InitialAuthSchema.Up()</c> via
/// <see cref="RoleSeedMigration.Seed(MigrationBuilder)"/>.
///
/// Each INSERT is guarded by a NOT EXISTS check so re-running
/// <c>dotnet ef database update</c> on an already-seeded database is safe.
/// </summary>
public static class RoleSeedMigration
{
    private static readonly (string Id, string Name, string NormalizedName)[] Roles =
    [
        (Guid.NewGuid().ToString(), "Patient", "PATIENT"),
        (Guid.NewGuid().ToString(), "Staff",   "STAFF"),
        (Guid.NewGuid().ToString(), "Admin",   "ADMIN")
    ];

    /// <summary>Inserts the three base roles if they do not already exist.</summary>
    public static void Seed(MigrationBuilder migrationBuilder)
    {
        foreach (var (id, name, normalizedName) in Roles)
        {
            // Idempotent: skip if a role with this NormalizedName already exists.
            migrationBuilder.Sql($"""
                INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
                SELECT '{id}', '{name}', '{normalizedName}', gen_random_uuid()::text
                WHERE NOT EXISTS (
                    SELECT 1 FROM "AspNetRoles"
                    WHERE "NormalizedName" = '{normalizedName}'
                );
                """);
        }
    }

    /// <summary>Removes the seeded roles during migration rollback.</summary>
    public static void Unseed(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DELETE FROM "AspNetRoles"
            WHERE "NormalizedName" IN ('PATIENT', 'STAFF', 'ADMIN');
            """);
    }
}
