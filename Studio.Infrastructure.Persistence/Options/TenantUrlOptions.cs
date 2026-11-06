namespace Studio.Infrastructure.Persistence.Options;

/// <summary>How tenant domains are turned into absolute URLs (<c>Tenancy</c>).</summary>
public sealed class TenantUrlOptions
{
    public const string SectionName = "Tenancy";

    /// <summary>
    /// Scheme applied to tenant domains stored without one (<c>http</c> or <c>https</c>). Domains stored with an
    /// explicit scheme keep it (store e.g. <c>http://localhost:57706</c> for a tenant served over plain http).
    /// Default <c>https</c>.
    /// </summary>
    public string DefaultScheme { get; set; } = "https";
}
