using System.ComponentModel.DataAnnotations;

namespace Studio.Api.Options;

/// <summary>
/// Per-address limits of the online booking website (<c>api/site/*</c>), called straight from customers' phones.
/// Section <c>RateLimiting:Site</c>. Mobile operators put many customers behind one address, so these budgets are wide
/// and only stop floods; the cost of SMS is capped per mobile number and per studio where the code is sent.
/// </summary>
public sealed class SiteRateLimitOptions
{
    public const string SectionName = "RateLimiting:Site";

    /// <summary>Calendar, slots, texts: per <see cref="ReadWindowSeconds"/>.</summary>
    [Range(1, 100_000)]
    public int ReadPermitLimit { get; init; } = 600;

    [Range(1, 3_600)]
    public int ReadWindowSeconds { get; init; } = 60;

    /// <summary>Captcha, sending and checking a code: per <see cref="WriteWindowSeconds"/>.</summary>
    [Range(1, 100_000)]
    public int OtpPermitLimit { get; init; } = 120;

    /// <summary>Holding a slot, submitting a booking (with its receipt), starting a payment: per <see cref="WriteWindowSeconds"/>.</summary>
    [Range(1, 100_000)]
    public int SubmitPermitLimit { get; init; } = 60;

    [Range(1, 3_600)]
    public int WriteWindowSeconds { get; init; } = 600;
}
