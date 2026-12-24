namespace Studio.Shared.Tenancy;

/// <summary>
/// Canonical form of <c>Tenant.WebsiteUrl</c>. Blank and <c>-</c> (the legacy "none" value) mean the studio has no website;
/// anything else is compared in <see cref="OriginHost"/> form.
/// </summary>
public static class WebsiteHost
{
    /// <summary>Canonical host, or <c>null</c> when the value means "no website" or cannot be parsed.</summary>
    public static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed == "-")
            return null;
        return OriginHost.Normalize(trimmed);
    }

    /// <summary>True for blank / <c>-</c>: no website, nothing to validate.</summary>
    public static bool IsNone(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed == "-";
    }
}
