using System.Security.Cryptography;

namespace Studio.Application.Features.Authentication;

/// <summary>Customer OTP rules shared by <c>SendCustomerOTP</c> and <c>VerifyOTP</c> (SEC-A02).</summary>
public static class OtpPolicy
{
    /// <summary>Codes are 6 digits without a leading zero (100000–999999).</summary>
    public const int MinCode = 100_000;
    public const int MaxCodeExclusive = 1_000_000;

    /// <summary>How long a sent code can be redeemed.</summary>
    public const int LifetimeSeconds = 120;

    /// <summary>Verification attempts allowed per code; after that a new code must be requested.</summary>
    public const int MaxVerifyAttempts = 5;

    /// <summary>Cryptographically random code (thread-safe, unlike a shared <see cref="Random"/>).</summary>
    public static int NewCode() => RandomNumberGenerator.GetInt32(MinCode, MaxCodeExclusive);
}
