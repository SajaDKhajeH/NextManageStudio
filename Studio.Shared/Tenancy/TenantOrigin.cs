namespace Studio.Shared.Tenancy;

/// <summary>
/// Builds the absolute origin (<c>scheme://host[:port]</c>) a tenant is served from, used for links sent to
/// customers (payment links, invoices) and gateway callbacks.
/// </summary>
public static class TenantOrigin
{
    /// <summary>
    /// Normalizes a stored tenant domain. A domain that already carries a scheme keeps it (any casing/whitespace);
    /// a bare host (<c>panel.example.ir</c>, <c>localhost:57706</c>) gets <paramref name="defaultScheme"/>.
    /// Path, query and trailing slash are dropped; a non-default port is kept. Returns <c>null</c> when unusable.
    /// </summary>
    public static string? Normalize(string? domain, string defaultScheme)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return null;

        var candidate = domain.Trim();
        if (!candidate.Contains("://", StringComparison.Ordinal))
            candidate = $"{defaultScheme}://{candidate}";

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host))
        {
            return null;
        }

        return uri.GetLeftPart(UriPartial.Authority); // scheme + host (+ port when not default), lower-cased scheme/host
    }

    /// <summary>
    /// Origin of an absolute URL (scheme + host + port), e.g. the tenant link a short URL was generated from.
    /// </summary>
    public static string OfUrl(string absoluteUrl)
        => new Uri(absoluteUrl, UriKind.Absolute).GetLeftPart(UriPartial.Authority);
}
