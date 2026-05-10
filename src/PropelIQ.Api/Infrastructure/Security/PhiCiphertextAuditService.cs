using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PropelIQ.Api.Infrastructure.Data;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// PHI ciphertext audit service for compliance verification.
/// Provides queries and helpers to verify encrypted columns contain only ciphertext (no plaintext PHI).
///
/// Usage:
///   - Run during compliance audits to generate evidence reports
///   - Verify no plaintext PHI persisted in encrypted columns
///   - Detect data integrity issues (unencrypted data in encrypted columns)
///
/// Compliance: FR-004 (encryption in transit/at rest), NFR-006 (AES-256), HIPAA audit requirements
/// </summary>
public interface IPhiCiphertextAuditService
{
    /// <summary>
    /// Audits specified table column for plaintext PHI.
    /// Returns count of rows with potential plaintext values.
    /// </summary>
    Task<int> AuditColumnForPlaintextAsync(string tableName, string columnName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates audit report for all known PHI columns.
    /// Returns dictionary mapping (table, column) to count of plaintext rows.
    /// </summary>
    Task<Dictionary<(string Table, string Column), int>> GenerateFullAuditReportAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets sample plaintext values from specified column (for investigation).
    /// Limited to first N rows to avoid large result sets.
    /// </summary>
    Task<List<string>> GetPlaintextSamplesAsync(string tableName, string columnName, int sampleSize = 10, CancellationToken cancellationToken = default);
}

public class PhiCiphertextAuditService : IPhiCiphertextAuditService
{
    private readonly IDbContextFactory<PropelIQDbContext> _dbContextFactory;
    private readonly ILogger<PhiCiphertextAuditService> _logger;

    /// <summary>
    /// Registry of known PHI columns to audit.
    /// Maps (schema, table, column) to description for reporting.
    /// </summary>
    private static readonly Dictionary<(string Schema, string Table, string Column), string> PhiColumnsRegistry = new()
    {
        // AppUser identity columns (encrypted as strings in database)
        { ("public", "AspNetUsers", "FirstName"), "User first name (encrypted text)" },
        { ("public", "AspNetUsers", "LastName"), "User last name (encrypted text)" },
        { ("public", "AspNetUsers", "Email"), "User email (encrypted text)" },
        { ("public", "AspNetUsers", "PhoneNumber"), "User phone (encrypted text)" },
        { ("public", "AspNetUsers", "DateOfBirth"), "User date of birth (encrypted text, yyyy-MM-dd)" },

        // Clinical document storage
        { ("public", "ClinicalDocuments", "StoragePath"), "S3/Azure blob path (encrypted text)" },

        // Clinical data points
        { ("public", "PatientClinicalDataPoints", "FieldValue"), "Clinical measurement value (encrypted text)" },

        // Calendar connections
        { ("public", "CalendarConnections", "ServiceToken"), "Calendar API token (encrypted text, if applicable)" },
    };

    public PhiCiphertextAuditService(
        IDbContextFactory<PropelIQDbContext> dbContextFactory,
        ILogger<PhiCiphertextAuditService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    /// <summary>
    /// Audits column for plaintext PHI.
    /// Strategy: Encrypted values use base64-like character sets and follow binary patterns.
    /// Plaintext check looks for common patterns (emails @, phone digits, names in common formats).
    /// </summary>
    public async Task<int> AuditColumnForPlaintextAsync(
        string tableName,
        string columnName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            await using var connection = context.Database.GetDbConnection() as NpgsqlConnection
                ?? throw new InvalidOperationException("Database connection is not NpgsqlConnection");

            await connection.OpenAsync(cancellationToken);

            // Query looks for values that are unlikely to be ciphertext:
            // - Email columns: contain @ and . (plaintext indicators)
            // - Name columns: contain 2+ consecutive letters (ciphertext is random)
            // - Phone columns: contain 7+ consecutive digits
            // - DateOfBirth columns: contain - (date format)
            var query = columnName switch
            {
                "Email" => $"SELECT COUNT(*) FROM {tableName} WHERE {columnName} IS NOT NULL AND {columnName} ~ '@'",
                "FirstName" or "LastName" => $"SELECT COUNT(*) FROM {tableName} WHERE {columnName} IS NOT NULL AND {columnName} ~ '[a-zA-Z]{{2,}}'",
                "PhoneNumber" => $"SELECT COUNT(*) FROM {tableName} WHERE {columnName} IS NOT NULL AND {columnName} ~ '[0-9]{{7,}}'",
                "DateOfBirth" => $"SELECT COUNT(*) FROM {tableName} WHERE {columnName} IS NOT NULL AND {columnName} ~ '^[0-9]{{4}}-[0-9]{{2}}-[0-9]{{2}}$'",
                _ => $"SELECT COUNT(*) FROM {tableName} WHERE {columnName} IS NOT NULL"
            };

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = query;
            cmd.CommandType = CommandType.Text;

            var result = await cmd.ExecuteScalarAsync(cancellationToken) as long? ?? 0;
            _logger.LogInformation("Audit {Table}.{Column}: {PlaintextCount} potential plaintext rows", tableName, columnName, result);

            return (int)result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Audit failed for {Table}.{Column}", tableName, columnName);
            throw;
        }
    }

    /// <summary>
    /// Generates full audit report for all known PHI columns.
    /// Returns dictionary of (table, column) -> plaintext row count.
    /// </summary>
    public async Task<Dictionary<(string Table, string Column), int>> GenerateFullAuditReportAsync(
        CancellationToken cancellationToken = default)
    {
        var report = new Dictionary<(string Table, string Column), int>();

        foreach (var ((schema, table, column), description) in PhiColumnsRegistry)
        {
            try
            {
                var plaintextCount = await AuditColumnForPlaintextAsync(table, column, cancellationToken);
                report[(table, column)] = plaintextCount;

                if (plaintextCount > 0)
                {
                    _logger.LogWarning("AUDIT ALERT: {Table}.{Column} contains {PlaintextCount} plaintext rows. Description: {Description}",
                        table, column, plaintextCount, description);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to audit {Table}.{Column}", table, column);
                report[(table, column)] = -1;  // Error indicator
            }
        }

        // Summary
        var failedColumns = report.Count(x => x.Value > 0);
        var totalPlaintextRows = report.Values.Where(v => v > 0).Sum();
        _logger.LogInformation("Audit complete: {FailedColumns} columns with plaintext, {TotalRows} total plaintext rows",
            failedColumns, totalPlaintextRows);

        return report;
    }

    /// <summary>
    /// Retrieves sample plaintext values for investigation.
    /// Limited to sampleSize rows to avoid large result sets.
    /// </summary>
    public async Task<List<string>> GetPlaintextSamplesAsync(
        string tableName,
        string columnName,
        int sampleSize = 10,
        CancellationToken cancellationToken = default)
    {
        var samples = new List<string>();

        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            await using var connection = context.Database.GetDbConnection() as NpgsqlConnection
                ?? throw new InvalidOperationException("Database connection is not NpgsqlConnection");

            await connection.OpenAsync(cancellationToken);

            var query = $"SELECT DISTINCT {columnName} FROM {tableName} " +
                $"WHERE {columnName} IS NOT NULL LIMIT {sampleSize}";

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = query;
            cmd.CommandType = CommandType.Text;

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var value = reader.GetString(0);
                samples.Add(value);
            }

            _logger.LogInformation("Retrieved {SampleCount} samples from {Table}.{Column}", samples.Count, tableName, columnName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get plaintext samples from {Table}.{Column}", tableName, columnName);
        }

        return samples;
    }
}
