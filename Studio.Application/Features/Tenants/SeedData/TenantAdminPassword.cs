using System.Security.Cryptography;

namespace Studio.Application.Features.Tenants.SeedData;

/// <summary>Random one-time password for a new tenant's first Admin (SEC-A07).</summary>
public static class TenantAdminPassword
{
    /// <summary>No look-alike characters (0/O, 1/l/I), so it can be read out or typed from a screen.</summary>
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";

    public const int Length = 14; // ≈ 81 bits of entropy

    public static string New() => RandomNumberGenerator.GetString(Alphabet, Length);
}
