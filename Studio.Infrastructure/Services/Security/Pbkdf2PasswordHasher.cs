using Microsoft.AspNetCore.Identity;
using Studio.Application.Common.Interfaces;
using System.Security.Cryptography;
using System.Text;
using IPasswordHasher = Studio.Application.Common.Interfaces.IPasswordHasher;

namespace Studio.Infrastructure.Services.Security;

/// <summary>
/// ASP.NET Core Identity v3 format (PBKDF2-HMAC-SHA512, 100k iterations, 128-bit salt, 256-bit subkey).
/// Also accepts legacy plaintext values (stored before hashing was introduced) and reports
/// <see cref="PasswordVerificationOutcome.SuccessRehashNeeded"/> so they get upgraded on next login.
/// </summary>
internal sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const byte IdentityV2FormatMarker = 0x00;
    private const byte IdentityV3FormatMarker = 0x01;

    private static readonly PasswordHasher<object> Inner = new();
    private static readonly Lazy<string> DummyHash = new(() => Inner.HashPassword(null!, Guid.NewGuid().ToString("N")));

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return Inner.HashPassword(null!, password);
    }

    public PasswordVerificationOutcome Verify(string storedHash, string providedPassword)
    {
        providedPassword ??= string.Empty;

        if (string.IsNullOrEmpty(storedHash))
        {
            // Equalize timing with a real verification, then fail.
            Inner.VerifyHashedPassword(null!, DummyHash.Value, providedPassword);
            return PasswordVerificationOutcome.Failed;
        }

        if (!IsIdentityHash(storedHash))
        {
            // Legacy plaintext row. Constant-time compare, then force an upgrade.
            var matches = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(storedHash), Encoding.UTF8.GetBytes(providedPassword));
            return matches && providedPassword.Length > 0
                ? PasswordVerificationOutcome.SuccessRehashNeeded
                : PasswordVerificationOutcome.Failed;
        }

        return Inner.VerifyHashedPassword(null!, storedHash, providedPassword) switch
        {
            PasswordVerificationResult.Success => PasswordVerificationOutcome.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationOutcome.SuccessRehashNeeded,
            _ => PasswordVerificationOutcome.Failed
        };
    }

    /// <summary>
    /// Identity hashes are base64 of ≥ 49 bytes (v2) / ≥ 61 bytes (v3) → ≥ 68 chars. Legacy plaintext was limited to
    /// 59 chars by the old column definition, so the two can never be confused.
    /// </summary>
    private static bool IsIdentityHash(string value)
    {
        var buffer = new byte[value.Length];
        if (!Convert.TryFromBase64String(value, buffer, out var length))
            return false;

        return (buffer[0] == IdentityV3FormatMarker && length >= 61)
            || (buffer[0] == IdentityV2FormatMarker && length == 49);
    }
}
