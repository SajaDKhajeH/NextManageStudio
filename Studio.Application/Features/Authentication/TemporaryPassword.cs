using System.Security.Cryptography;

namespace Studio.Application.Features.Authentication;

/// <summary>One-time passwords issued by staff password recovery (<c>ResetPasswordByOTP</c>).</summary>
public static class TemporaryPassword
{
    /// <summary>No look-alike characters (0/O, 1/l/I), so the value is easy to type from an SMS.</summary>
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public const int Length = 10;

    /// <summary>Cryptographically random, ~57 bits of entropy.</summary>
    public static string New() => RandomNumberGenerator.GetString(Alphabet, Length);
}
