using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Tenants;

/// <summary>
/// One studio, one address: the panel <c>DomainName</c> and the booking website <c>WebsiteUrl</c> identify a studio on
/// different endpoints, so no host may be used twice, in either field, by any studio (compared in canonical host form).
/// </summary>
public static class TenantAddressRules
{
    public const string InvalidWebsite = "آدرس سایت وارد شده معتبر نیست";
    public const string WebsiteInUse = "این آدرس سایت قبلاً برای یک آتلیه ثبت شده است یا با دامنه پنل یک آتلیه یکی است";
    public const string DomainIsAWebsite = "این دامنه قبلاً به‌عنوان آدرس سایت یک آتلیه ثبت شده است";

    public sealed record Row(int Id, string DomainName, string WebsiteUrl);

    /// <summary>Website to be saved; <c>null</c> when it is fine (or "none"), otherwise the refusal.</summary>
    public static Result? CheckWebsite(string? website, int selfId, IReadOnlyCollection<Row> all, string? ownDomain = null)
    {
        if (WebsiteHost.IsNone(website))
            return null;

        var host = WebsiteHost.Normalize(website);
        if (host is null)
            return Result.Invalid(InvalidWebsite);

        // The studio's own (possibly new) panel domain is not in <paramref name="all"/> yet when it changes in the same request.
        var taken = (ownDomain is not null && OriginHost.Normalize(ownDomain) == host) || all.Any(r => (r.Id != selfId && WebsiteHost.Normalize(r.WebsiteUrl) == host)
                                 || OriginHost.Normalize(r.DomainName) == host);
        return taken ? Result.Conflict(WebsiteInUse) : null;
    }

    /// <summary>
    /// Canonical website host → the studio that owns it. A host two or more studios share maps to <c>null</c>: nobody is
    /// served rather than the wrong studio. Blank, <c>-</c> and unusable addresses are not in the result.
    /// </summary>
    public static Dictionary<string, int?> WebsiteOwners(IEnumerable<Row> studios)
        => studios
            .Select(r => (Host: WebsiteHost.Normalize(r.WebsiteUrl), r.Id))
            .Where(x => x.Host is not null)
            .GroupBy(x => x.Host!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count() == 1 ? (int?)g.Single().Id : null, StringComparer.OrdinalIgnoreCase);

    /// <summary>A panel domain must not be any studio's website address.</summary>
    public static Result? CheckDomain(string domain, IReadOnlyCollection<Row> all)
    {
        var host = OriginHost.Normalize(domain);
        return all.Any(r => WebsiteHost.Normalize(r.WebsiteUrl) == host) ? Result.Conflict(DomainIsAWebsite) : null;
    }
}
