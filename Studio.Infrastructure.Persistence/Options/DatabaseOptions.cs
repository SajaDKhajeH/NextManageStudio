namespace Studio.Infrastructure.Persistence.Options;

/// <summary>Database settings. Bound from <c>Database</c> + <c>ConnectionStrings:StudioConnectionString</c>; validated on start.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string ConnectionStringName = "StudioConnectionString";

    /// <summary>Populated from <c>ConnectionStrings:StudioConnectionString</c>. Required.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Apply pending EF Core migrations at application start. Default <c>false</c>;
    /// enabled in <c>appsettings.Development.json</c>. A failed migration stops the application.
    /// </summary>
    public bool MigrateOnStartup { get; set; }
}
