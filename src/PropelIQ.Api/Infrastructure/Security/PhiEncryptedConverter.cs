using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace PropelIQ.Api.Infrastructure.Security;

public sealed class PhiEncryptedConverter : ValueConverter<string, string>
{
    public PhiEncryptedConverter(IEncryptionService encryptionService)
        : base(
            plaintext => encryptionService.Encrypt(plaintext),
            ciphertext => encryptionService.Decrypt(ciphertext))
    {
    }
}
