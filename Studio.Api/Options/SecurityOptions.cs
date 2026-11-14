namespace Studio.Api.Options;

/// <summary>Transport security settings (<c>Security</c>).</summary>
public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    /// <summary>
    /// Redirect HTTP → HTTPS. Default <c>false</c> because TLS may be terminated in front of the app (IIS/reverse proxy);
    /// enable once the hosting topology guarantees HTTPS reaches the app (or forwarded headers are configured).
    /// HSTS is always emitted on HTTPS responses outside Development.
    /// </summary>
    public bool EnforceHttpsRedirection { get; init; }
}
