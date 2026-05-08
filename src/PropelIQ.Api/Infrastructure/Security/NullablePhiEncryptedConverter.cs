using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace PropelIQ.Api.Infrastructure.Security;

public sealed class NullablePhiEncryptedConverter : ValueConverter<string?, string?>
{
    public NullablePhiEncryptedConverter(IEncryptionService encryptionService)
        : base(
            plaintext => plaintext == null ? null : encryptionService.Encrypt(plaintext),
            ciphertext => ciphertext == null ? null : encryptionService.Decrypt(ciphertext))
    {
    }
}
