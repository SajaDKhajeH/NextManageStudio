using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Studio.Application.Features.ProjectPhotos;

namespace Studio.Infrastructure.Services.Security;

/// <inheritdoc cref="IStorageSecretProtector"/>
public sealed class StorageSecretProtector(IDataProtectionProvider dataProtection, ILogger<StorageSecretProtector> logger) : IStorageSecretProtector
{
    // Part of the key derivation: changing it makes every stored password unreadable.
    private readonly IDataProtector _protector = dataProtection.CreateProtector("Studio.TenantStorage.Password.v1");

    public string Protect(string password) => _protector.Protect(password);

    public string? Unprotect(string protectedPassword)
    {
        try
        {
            return _protector.Unprotect(protectedPassword);
        }
        catch (CryptographicException)
        {
            logger.LogError("The stored password of a photo host cannot be decrypted; it has to be entered again.");
            return null;
        }
    }
}
