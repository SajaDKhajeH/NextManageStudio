using System.Security.Cryptography;
using System.Text;

namespace Studio.Application.Features.Authentication.Sessions;

/// <summary>Random values of refresh tokens and login tickets. They carry 256 bits, so a plain SHA-256 is stored.</summary>
public static class SessionSecrets
{
    public static string New()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static bool SameHash(string a, string b)
        => a != null && b != null && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    public static bool TrySplit(string refreshToken, out string key, out string secret)
    {
        var parts = refreshToken?.Split('.') ?? [];
        (key, secret) = parts.Length == 2 ? (parts[0], parts[1]) : (null, null);
        return !string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(secret);
    }
}

public static class SessionRevokeReasons
{
    public const string Logout = "Logout";
    public const string ByUser = "ByUser";
    public const string ByAdmin = "ByAdmin";
    public const string TokenReuse = "TokenReuse";
    public const string PasswordChanged = "PasswordChanged";
    public const string Deactivated = "Deactivated";
    public const string RoleSwitched = "RoleSwitched";
    public const string TwoFactorChanged = "TwoFactorChanged";
    public const string MoneyUnitChanged = "MoneyUnitChanged";
}
