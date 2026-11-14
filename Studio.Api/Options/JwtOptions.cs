using System.ComponentModel.DataAnnotations;

namespace Studio.Api.Options;

/// <summary>JWT issuing/validation settings (<c>JwtSettings</c>). Validated at startup.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "JwtSettings";

    /// <summary>HMAC-SHA256 signing key. Must be at least 32 characters (256 bits). Supply via user-secrets / environment, never commit for non-dev.</summary>
    [Required, MinLength(32)]
    public string Secret { get; init; } = string.Empty;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Access-token lifetime in minutes (1 minute … 365 days). Default 1 day.</summary>
    [Range(1, 525_600)]
    public int ExpiryMinutes { get; init; } = 1_440;
}
