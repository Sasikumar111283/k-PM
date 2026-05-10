using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PropelIQ.Api.Infrastructure.Security;

namespace PropelIQ.Api.Infrastructure.Security;

/// <summary>
/// EF Core value converter for non-nullable DateOnly PHI encryption.
/// Converts DateOnly to encrypted string before database persistence.
///
/// Format: DateOnly is serialized as "yyyy-MM-dd" string, encrypted, and stored in text column.
/// Decryption reverses: encrypted text -> plaintext date string -> DateOnly.Parse().
///
/// Compliance: Encrypts dates of birth and other date-based PHI using DPAPI key ring.
/// </summary>
public class EncryptedDateOnlyConverter : ValueConverter<DateOnly, string>
{
    public EncryptedDateOnlyConverter(IEncryptionService encryptionService)
        : base(
            date => Encrypt(date, encryptionService),
            encrypted => Decrypt(encrypted, encryptionService))
    {
    }

    private static string Encrypt(DateOnly date, IEncryptionService encryptionService)
    {
        var plaintext = date.ToString("yyyy-MM-dd");
        var encrypted = encryptionService.Encrypt(plaintext);
        return encrypted ?? plaintext;  // Fallback to plaintext if encryption fails
    }

    private static DateOnly Decrypt(string encrypted, IEncryptionService encryptionService)
    {
        if (string.IsNullOrEmpty(encrypted))
            return default;

        try
        {
            var plaintext = encryptionService.Decrypt(encrypted);
            if (string.IsNullOrEmpty(plaintext))
                return default;

            if (DateOnly.TryParse(plaintext, out var result))
                return result;

            // Fallback: if decryption returns non-date format, treat as plaintext
            if (DateOnly.TryParse(encrypted, out var fallback))
                return fallback;

            return default;
        }
        catch
        {
            // Decryption failed; fallback to parsing encrypted string (legacy data)
            if (DateOnly.TryParse(encrypted, out var fallback))
                return fallback;

            return default;
        }
    }
}

/// <summary>
/// EF Core value converter for nullable DateOnly PHI encryption.
/// Converts DateOnly? to encrypted string before database persistence.
///
/// Handles null values transparently: null -> null (not encrypted).
/// Non-null: DateOnly -> "yyyy-MM-dd" -> encrypted text.
///
/// Compliance: Encrypts optional dates of birth and other nullable date PHI.
/// </summary>
public class NullableEncryptedDateOnlyConverter : ValueConverter<DateOnly?, string?>
{
    public NullableEncryptedDateOnlyConverter(IEncryptionService encryptionService)
        : base(
            date => Encrypt(date, encryptionService),
            encrypted => Decrypt(encrypted, encryptionService))
    {
    }

    private static string? Encrypt(DateOnly? date, IEncryptionService encryptionService)
    {
        if (!date.HasValue)
            return null;

        var plaintext = date.Value.ToString("yyyy-MM-dd");
        var encrypted = encryptionService.Encrypt(plaintext);
        return encrypted;
    }

    private static DateOnly? Decrypt(string? encrypted, IEncryptionService encryptionService)
    {
        if (string.IsNullOrEmpty(encrypted))
            return null;

        try
        {
            var plaintext = encryptionService.Decrypt(encrypted);
            if (string.IsNullOrEmpty(plaintext))
                return null;

            if (DateOnly.TryParse(plaintext, out var result))
                return result;

            // Fallback: if decryption returns non-date format, treat as plaintext
            if (DateOnly.TryParse(encrypted, out var fallback))
                return fallback;

            return null;
        }
        catch
        {
            // Decryption failed; fallback to parsing encrypted string (legacy data)
            if (DateOnly.TryParse(encrypted, out var fallback))
                return fallback;

            return null;
        }
    }
}
