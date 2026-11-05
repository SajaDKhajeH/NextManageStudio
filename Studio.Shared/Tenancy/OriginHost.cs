namespace Studio.Shared.Tenancy;

/// <summary>
/// Canonical host form used to compare request origins with tenant domains:
/// lower-case, no scheme/path, no leading <c>www.</c>, port kept only when non-default.
/// </summary>
public static class OriginHost
{
    /// <summary>
    /// Normalizes a bare host (<c>panel.example.com</c>, <c>localhost:57706</c>) or an absolute URL
    /// (<c>https://www.example.com/</c>). Returns <c>null</c> for blank/unparseable input.
    /// </summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var candidate = value.Trim();
        if (!candidate.Contains("://", StringComparison.Ordinal))
            candidate = "http://" + candidate;

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
            return null;

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal))
            host = host[4..];

        return uri.IsDefaultPort ? host : $"{host}:{uri.Port}";
    }
}
