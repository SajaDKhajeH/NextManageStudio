namespace Studio.Infrastructure.Persistence.Options;

/// <summary>Caching of tenant lookups (<c>Tenancy:Cache</c>).</summary>
public sealed class TenancyCacheOptions
{
    public const string SectionName = "Tenancy:Cache";

    /// <summary>How long a resolved tenant / the origin allow-list is cached.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long an unknown API key / domain is remembered as "not found" (limits DB probing).</summary>
    public TimeSpan NotFoundDuration { get; set; } = TimeSpan.FromSeconds(30);
}
