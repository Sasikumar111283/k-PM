using Microsoft.AspNetCore.DataProtection;

namespace PropelIQ.Api.Infrastructure.Security;

public sealed class DataProtectionEncryptionService : IEncryptionService
{
    private const string Purpose = "PropelIQ.PHI.v1";
    private readonly IDataProtector _protector;

    public DataProtectionEncryptionService(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(Purpose);
    }

    public string Encrypt(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
        {
            return plaintext;
        }

        return _protector.Protect(plaintext);
    }

    public string Decrypt(string ciphertext)
    {
        if (string.IsNullOrEmpty(ciphertext))
        {
            return ciphertext;
        }

        return _protector.Unprotect(ciphertext);
    }
}
