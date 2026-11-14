using System.ComponentModel.DataAnnotations;

namespace Studio.Api.Options;

/// <summary>
/// Per-client-IP limit shared by all <c>Authentication/*</c> endpoints (login, captcha, OTP send/verify) — SEC-A02.
/// Section <c>RateLimiting:Auth</c>. The budget is per IP, so keep it high enough for several staff logging in
/// from one office NAT; brute force of a single OTP is additionally capped by <c>OtpPolicy.MaxVerifyAttempts</c>.
/// </summary>
public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    [Range(1, 10_000)]
    public int PermitLimit { get; init; } = 20;

    [Range(1, 3_600)]
    public int WindowSeconds { get; init; } = 60;
}
