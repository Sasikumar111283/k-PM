using System.IO;
using Microsoft.AspNetCore.DataProtection;

namespace PropelIQ.Api.Infrastructure.Security;

public static class EncryptionServiceExtensions
{
    public static IServiceCollection AddEncryptionService(this IServiceCollection services, IConfiguration configuration)
    {
        var keyRingPath = configuration["DataProtection:KeyRingPath"];
        if (string.IsNullOrWhiteSpace(keyRingPath))
        {
            throw new InvalidOperationException(
                "DataProtection:KeyRingPath is not configured. Set this to an ACL-restricted directory path.");
        }

        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keyRingPath))
            .SetApplicationName("PropelIQ");

        services.AddSingleton<IEncryptionService, DataProtectionEncryptionService>();

        return services;
    }
}
