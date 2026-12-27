using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Tenants;

/// <summary>
/// One studio, one address: the panel <c>DomainName</c> and the booking website <c>BookingUrl</c> identify a studio on
/// different endpoints, so no host may be used twice, in either field, by any studio (compared in canonical host form).
/// The studio's own <c>WebsiteUrl</c> identifies nothing and only has to be an address.
/// </summary>
public static class TenantAddressRules
{
    public const string InvalidWebsite = "آدرس سایت وارد شده معتبر نیست";
    public const string InvalidBooking = "آدرس سایت نوبت‌دهی وارد شده معتبر نیست";
    public const string BookingInUse = "این آدرس سایت نوبت‌دهی قبلاً برای یک آتلیه ثبت شده است یا با دامنه پنل یک آتلیه یکی است";
    public const string DomainIsABooking = "این دامنه قبلاً به‌عنوان آدرس سایت نوبت‌دهی یک آتلیه ثبت شده است";

    public sealed record Row(int Id, string DomainName, string BookingUrl);

    /// <summary>The studio's own website: <c>null</c> when it is an address or "none", otherwise the refusal.</summary>
    public static Result? CheckWebsite(string? website)
        => WebsiteHost.IsNone(website) || WebsiteHost.Normalize(website) is not null ? null : Result.Invalid(InvalidWebsite);

    /// <summary>Booking website to be saved; <c>null</c> when it is fine (or "none"), otherwise the refusal.</summary>
    public static Result? CheckBooking(string? booking, int selfId, IReadOnlyCollection<Row> all, string? ownDomain = null)
    {
        if (WebsiteHost.IsNone(booking))
            return null;

        var host = WebsiteHost.Normalize(booking);
        if (host is null)
            return Result.Invalid(InvalidBooking);

        // The studio's own (possibly new) panel domain is not in <paramref name="all"/> yet when it changes in the same request.
        var taken = (ownDomain is not null && OriginHost.Normalize(ownDomain) == host) || all.Any(r => (r.Id != selfId && WebsiteHost.Normalize(r.BookingUrl) == host)
                                 || OriginHost.Normalize(r.DomainName) == host);
        return taken ? Result.Conflict(BookingInUse) : null;
    }

    /// <summary>
    /// Canonical booking host → the studio that owns it. A host two or more studios share maps to <c>null</c>: nobody is
    /// served rather than the wrong studio. Blank, <c>-</c> and unusable addresses are not in the result.
    /// </summary>
    public static Dictionary<string, int?> BookingOwners(IEnumerable<Row> studios)
        => studios
            .Select(r => (Host: WebsiteHost.Normalize(r.BookingUrl), r.Id))
            .Where(x => x.Host is not null)
            .GroupBy(x => x.Host!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count() == 1 ? (int?)g.Single().Id : null, StringComparer.OrdinalIgnoreCase);

    /// <summary>A panel domain must not be any studio's booking website.</summary>
    public static Result? CheckDomain(string domain, IReadOnlyCollection<Row> all)
    {
        var host = OriginHost.Normalize(domain);
        return all.Any(r => WebsiteHost.Normalize(r.BookingUrl) == host) ? Result.Conflict(DomainIsABooking) : null;
    }
}
