using System.ComponentModel.DataAnnotations;

namespace Studio.Api.Options;

/// <summary>
/// Limits of the tenant public API (<c>api/public/*</c>) — SEC-S02. Section <c>RateLimiting:PublicApi</c>.
/// The caller is normally a studio's website server, so one address carries all its visitors (and, on shared hosting,
/// several studios): the address budget is wide and only stops floods, the studio budget is the real limit.
/// </summary>
public sealed class PublicApiRateLimitOptions
{
    public const string SectionName = "RateLimiting:PublicApi";

    /// <summary>Requests per client address, counted before the API key is checked.</summary>
    [Range(1, 100_000)]
    public int AddressPermitLimit { get; init; } = 240;

    /// <summary>Requests per studio, counted after its API key (or origin) was accepted.</summary>
    [Range(1, 100_000)]
    public int TenantPermitLimit { get; init; } = 60;

    /// <summary>Bookings (non-GET) per studio; they also count towards <see cref="TenantPermitLimit"/>.</summary>
    [Range(1, 100_000)]
    public int TenantWritePermitLimit { get; init; } = 20;

    [Range(1, 3_600)]
    public int WindowSeconds { get; init; } = 60;
}
