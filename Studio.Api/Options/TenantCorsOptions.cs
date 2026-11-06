namespace Studio.Api.Options;

/// <summary>CORS settings (<c>Cors</c>). Tenant domains come from the database; these are extra, static origins.</summary>
public sealed class TenantCorsOptions
{
    public const string SectionName = "Cors";

    /// <summary>Additional allowed origins, e.g. <c>http://localhost:57706</c> for local frontend development.</summary>
    // No code default: environment-specific origins belong in configuration (e.g. appsettings.Development.json).
    public string[] AdditionalOrigins { get; init; } = [];

    /// <summary>How long browsers may cache a preflight response.</summary>
    public TimeSpan PreflightMaxAge { get; init; } = TimeSpan.FromMinutes(10);
}
