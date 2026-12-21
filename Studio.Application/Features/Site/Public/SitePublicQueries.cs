using Studio.Application.Common.Interfaces;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Site.Public;

/// <summary>The studio switched its website on (the platform feature is checked by the controller filter).</summary>
internal static class SiteGate
{
    public const string Closed = "سایت نوبت‌دهی فعال نیست";

    public static Task<bool> IsOpenAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => uow.SiteProfiles.AsNoTracking().AnyAsync(x => x.Enabled, ct);
}

internal static class SiteCatalogLoader
{
    public static Task<Dictionary<long, BookingPattern>> PatternsAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => uow.BookingPatterns.AsNoTracking().ToDictionaryAsync(x => x.Id, ct);

    public static async Task<List<SiteCatalog.ItemRow>> ItemsAsync(IStudioUnitOfWork uow, Categories category, CancellationToken ct)
        => await uow.Items.AsNoTracking()
            .Where(x => x.CategoryId == (short)category)
            .OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .Select(x => new SiteCatalog.ItemRow(x.Id, x.Title, x.Active, x.ParentId))
            .ToListAsync(ct);
}

public record GetSiteBootstrapQuery : IRequest<Result<SiteBootstrapDto>>;

public class GetSiteBootstrapQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenant)
    : IRequestHandler<GetSiteBootstrapQuery, Result<SiteBootstrapDto>>
{
    public async Task<Result<SiteBootstrapDto>> Handle(GetSiteBootstrapQuery request, CancellationToken ct)
    {
        if (!await SiteGate.IsOpenAsync(uow, ct))
            return Result<SiteBootstrapDto>.NotFound(SiteGate.Closed);

        // A fixed number of queries, whatever the number of types, halls or samples.
        var patterns = await SiteCatalogLoader.PatternsAsync(uow, ct);
        var topics = await uow.SiteTopics.AsNoTracking().Where(x => x.Shown).OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct);
        var topicItems = (await SiteCatalogLoader.ItemsAsync(uow, Categories.ProjectType, ct)).Where(x => x.Active).ToDictionary(x => x.Id);
        var hallTopics = await uow.HallTopics.AsNoTracking().Where(x => x.Active).ToListAsync(ct);
        var halls = await SiteCatalogLoader.ItemsAsync(uow, Categories.Hall, ct);
        var locations = await SiteCatalogLoader.ItemsAsync(uow, Categories.Location, ct);
        var profiles = await uow.LocationProfiles.AsNoTracking().ToDictionaryAsync(x => x.ItemId, ct);
        var media = await uow.SiteMedias.AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new { x.PublicId, x.Purpose, x.SiteTopicId }).ToListAsync(ct);
        var discovery = await SiteCatalogLoader.ItemsAsync(uow, Categories.DiscoveryMethod, ct);
        var contact = await uow.Tenants.AsNoTracking().Where(x => x.Id == tenant.CurrentTenant.TenantId)
            .Select(x => new { x.Tel, x.Mobile, x.Instagram }).SingleOrDefaultAsync(ct);

        var result = new List<SiteTopicDto>();
        foreach (var topic in topics)
        {
            if (!topicItems.TryGetValue(topic.ItemId, out var item) || !SiteBookingRules.IsTopicOffered(topic, patterns))
                continue;
            // A type nobody can book (no usable hall) would lead the customer to a dead end.
            if (SiteCatalog.OfferedLocations(topic, patterns, hallTopics, halls, locations, profiles).Count == 0)
                continue;
            var pattern = SiteBookingRules.EffectivePattern(topic, null, patterns);
            result.Add(new SiteTopicDto(item.Id, item.Title, topic.Description ?? "", BookingPatternKinds.Key(pattern.Kind), pattern.Title,
                media.Where(m => m.Purpose == SiteMediaPurpose.Sample && m.SiteTopicId == topic.Id).Select(m => m.PublicId).ToList()));
        }

        return Result<SiteBootstrapDto>.Ok(new SiteBootstrapDto(
            tenant.CurrentTenant.TenantName,
            media.Where(m => m.Purpose == SiteMediaPurpose.Logo).Select(m => (Guid?)m.PublicId).FirstOrDefault(),
            result,
            discovery.Where(x => x.Active).Select(x => new SiteOptionDto(x.Id, x.Title)).ToList(),
            SiteCatalog.ContactPhone(contact?.Tel, contact?.Mobile),
            SiteCatalog.InstagramHandle(contact?.Instagram),
            // The unit of the deposit amount (the studio's currency setting): the site shows «تومان» or «ریال» next to it.
            await Features.CustomerBalances.CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct)));
    }
}

/// <summary>Name and logo only. Not behind <see cref="SiteGate"/>: a closed site still shows whose site it is.</summary>
public record GetSiteBrandQuery : IRequest<Result<SiteBrandDto>>;

public class GetSiteBrandQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenant)
    : IRequestHandler<GetSiteBrandQuery, Result<SiteBrandDto>>
{
    public async Task<Result<SiteBrandDto>> Handle(GetSiteBrandQuery request, CancellationToken ct)
    {
        var logoId = await uow.SiteMedias.AsNoTracking()
            .Where(x => x.Purpose == SiteMediaPurpose.Logo)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => (Guid?)x.PublicId)
            .FirstOrDefaultAsync(ct);
        return Result<SiteBrandDto>.Ok(new SiteBrandDto(tenant.CurrentTenant.TenantName, logoId));
    }
}

public record GetSiteHallsQuery(long TopicId) : IRequest<Result<List<SiteLocationDto>>>;

public class GetSiteHallsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteHallsQuery, Result<List<SiteLocationDto>>>
{
    public async Task<Result<List<SiteLocationDto>>> Handle(GetSiteHallsQuery request, CancellationToken ct)
    {
        if (!await SiteGate.IsOpenAsync(uow, ct))
            return Result<List<SiteLocationDto>>.NotFound(SiteGate.Closed);

        var topic = await uow.SiteTopics.AsNoTracking().FirstOrDefaultAsync(x => x.ItemId == request.TopicId && x.Shown, ct);
        if (topic is null)
            return Result<List<SiteLocationDto>>.NotFound("نوع عکاسی یافت نشد");

        var patterns = await SiteCatalogLoader.PatternsAsync(uow, ct);
        var hallTopics = await uow.HallTopics.AsNoTracking().Where(x => x.SiteTopicId == topic.Id && x.Active).ToListAsync(ct);
        var halls = await SiteCatalogLoader.ItemsAsync(uow, Categories.Hall, ct);
        var locations = await SiteCatalogLoader.ItemsAsync(uow, Categories.Location, ct);
        var profiles = await uow.LocationProfiles.AsNoTracking().ToDictionaryAsync(x => x.ItemId, ct);

        return Result<List<SiteLocationDto>>.Ok(SiteCatalog.OfferedLocations(topic, patterns, hallTopics, halls, locations, profiles));
    }
}

/// <summary>An image of the site by its unguessable id. The studio comes from the row itself: image tags send no Origin.</summary>
public record GetSiteMediaQuery(Guid PublicId) : IRequest<Result<SiteMediaFile>>;

public sealed record SiteMediaFile(string ContentType, byte[] Content);

public class GetSiteMediaQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteMediaQuery, Result<SiteMediaFile>>
{
    public const string NotFoundMessage = "تصویر یافت نشد";

    public async Task<Result<SiteMediaFile>> Handle(GetSiteMediaQuery request, CancellationToken ct)
    {
        // The only read that crosses the tenant filter, and only for one row found by its random id.
        var row = await uow.SiteMedias.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.PublicId == request.PublicId)
            .Select(x => new { x.TenantId, x.ContentType, x.Content, x.Purpose })
            .FirstOrDefaultAsync(ct);
        if (row is null || row.Purpose == SiteMediaPurpose.Retired)
            return Result<SiteMediaFile>.NotFound(NotFoundMessage);

        // From here on the studio is the row's: the same gates as the rest of the site, and the same answer when closed.
        // The logo is the exception to the studio's own switch: a closed site still shows it in the header.
        uow.UseTenant(row.TenantId);
        if (!await TenantFeatureStore.IsEnabledAsync(uow, TenantFeatureKeys.BookingWebsite, ct)
            || (row.Purpose != SiteMediaPurpose.Logo && !await SiteGate.IsOpenAsync(uow, ct)))
            return Result<SiteMediaFile>.NotFound(NotFoundMessage);

        return Result<SiteMediaFile>.Ok(new SiteMediaFile(row.ContentType, row.Content));
    }
}
