using Studio.Domain.Entities;

namespace Studio.Application.Features.Site.Public;

public sealed record SiteTopicDto(long Id, string Title, string Description, string PatternKey, string PatternTitle, List<Guid> Samples);

/// <param name="PatternKey">The type's form path (a hall never changes it). Kept only for websites built before 2026-12-21, which read it
/// from the hall; newer ones take the path from the type.</param>
public sealed record SiteHallDto(long Id, string Title, string PatternKey, string PatternTitle);

public sealed record SiteLocationDto(long Id, string Title, string City, string Address, List<SiteHallDto> Halls);

public sealed record SiteOptionDto(long Id, string Title);

/// <summary>Everything the first screen needs. No payment or bank data: that comes only with a hold.</summary>
public sealed record SiteBootstrapDto(string BusinessName, Guid? LogoId, List<SiteTopicDto> Topics, List<SiteOptionDto> DiscoveryMethods, string Phone, string Instagram, bool IsToman);

/// <summary>The studio's name and logo: shown in the header even while the studio has switched its website off.</summary>
public sealed record SiteBrandDto(string BusinessName, Guid? LogoId);

/// <summary>What the public site is allowed to offer, from already-loaded rows (pure, so it is tested without a database).</summary>
public static class SiteCatalog
{
    /// <summary>The studio's public contact number for the help dialog: the office phone, else the mobile, else empty.</summary>
    /// <summary>
    /// The page's handle for a link on the site. Anything that is not a plain handle (or a profile link to one) gives empty,
    /// so a stored value can never turn into another address or markup.
    /// </summary>
    public static string InstagramHandle(string raw)
    {
        var v = raw?.Trim() ?? "";
        foreach (var prefix in new[] { "https://", "http://" })
            if (v.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { v = v[prefix.Length..]; break; }
        foreach (var host in new[] { "www.instagram.com/", "instagram.com/" })
            if (v.StartsWith(host, StringComparison.OrdinalIgnoreCase)) { v = v[host.Length..]; break; }
        v = v.TrimStart('@').TrimEnd('/');
        return v.Length is >= 1 and <= 30 && v.All(c => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '.' or '_')
            ? v
            : "";
    }

    public static string ContactPhone(string tel, string mobile)
        => !string.IsNullOrWhiteSpace(tel) ? tel.Trim() : mobile?.Trim() ?? "";

    public sealed record ItemRow(long Id, string Title, bool Active, long? ParentId);

    /// <summary>
    /// The branches and halls a customer can book for <paramref name="topic"/>: the type is offered, the branch is active with
    /// a city and address, the hall is active under it and has its own usable row for the type. Anything else is not shown.
    /// </summary>
    public static List<SiteLocationDto> OfferedLocations(
        SiteTopic topic,
        IReadOnlyDictionary<long, BookingPattern> patterns,
        IEnumerable<HallTopic> hallTopics,
        IEnumerable<ItemRow> halls,
        IEnumerable<ItemRow> locations,
        IReadOnlyDictionary<long, LocationProfile> locationProfiles)
    {
        var hallRows = halls.Where(h => h.Active).ToDictionary(h => h.Id);
        var offered = new List<(ItemRow Hall, BookingPattern Pattern)>();
        foreach (var hallTopic in hallTopics.Where(x => x.SiteTopicId == topic.Id))
        {
            if (!hallRows.TryGetValue(hallTopic.HallId, out var hall) || hall.ParentId is null)
                continue;
            if (!SiteBookingRules.IsHallOffered(topic, hallTopic, patterns))
                continue;
            offered.Add((hall, SiteBookingRules.EffectivePattern(topic, patterns)));
        }

        var result = new List<SiteLocationDto>();
        foreach (var location in locations.Where(l => l.Active))
        {
            if (!locationProfiles.TryGetValue(location.Id, out var profile) || !SiteBookingRules.IsLocationComplete(profile))
                continue;
            var inLocation = offered.Where(x => x.Hall.ParentId == location.Id).OrderBy(x => x.Hall.Id).ToList();
            if (inLocation.Count == 0)
                continue;
            result.Add(new SiteLocationDto(location.Id, location.Title, profile.City.Trim(), profile.Address.Trim(),
                inLocation.Select(x => new SiteHallDto(x.Hall.Id, x.Hall.Title, BookingPatternKinds.Key(x.Pattern.Kind), x.Pattern.Title)).ToList()));
        }
        return result;
    }
}
