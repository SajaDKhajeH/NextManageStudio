using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Site;

public sealed record SitePatternAdminDto(long Id, string Key, string Title, bool Active);
public sealed record SiteTopicAdminDto(long ItemId, string Title, bool ItemActive, bool Shown, string Description, long? PatternId, short SortOrder, List<Guid> Samples);
public sealed record SiteLocationAdminDto(long ItemId, string Title, bool ItemActive, string City, string Address);
public sealed record SiteHallTopicAdminDto(long TopicItemId, bool Active, long? PatternOverrideId, int? SlotMinutes);
public sealed record SiteHallAdminDto(long ItemId, string Title, bool ItemActive, long? LocationId, List<SiteHallTopicAdminDto> Topics);
public sealed record SiteCatalogAdminDto(List<SitePatternAdminDto> Patterns, List<SiteTopicAdminDto> Topics, List<SiteLocationAdminDto> Locations, List<SiteHallAdminDto> Halls, Guid? Logo);

/// <summary>Everything the settings page edits about services, branches and halls, in a fixed number of queries.</summary>
public record GetSiteCatalogAdminQuery : IRequest<Result<SiteCatalogAdminDto>>;

public class GetSiteCatalogAdminQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteCatalogAdminQuery, Result<SiteCatalogAdminDto>>
{
    public async Task<Result<SiteCatalogAdminDto>> Handle(GetSiteCatalogAdminQuery request, CancellationToken ct)
    {
        var patterns = await uow.BookingPatterns.AsNoTracking().OrderBy(x => x.Kind).ToListAsync(ct);
        var types = await SiteCatalogLoader.ItemsAsync(uow, Categories.ProjectType, ct);
        var topics = await uow.SiteTopics.AsNoTracking().ToListAsync(ct);
        var halls = await SiteCatalogLoader.ItemsAsync(uow, Categories.Hall, ct);
        var locations = await SiteCatalogLoader.ItemsAsync(uow, Categories.Location, ct);
        var profiles = await uow.LocationProfiles.AsNoTracking().ToDictionaryAsync(x => x.ItemId, ct);
        var hallTopics = await uow.HallTopics.AsNoTracking().ToListAsync(ct);
        var media = await uow.SiteMedias.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new { x.PublicId, x.Purpose, x.SiteTopicId }).ToListAsync(ct);

        var topicByItem = topics.ToDictionary(x => x.ItemId);
        var itemByTopic = topics.ToDictionary(x => x.Id, x => x.ItemId);
        return Result<SiteCatalogAdminDto>.Ok(new SiteCatalogAdminDto(
            patterns.Select(p => new SitePatternAdminDto(p.Id, BookingPatternKinds.Key(p.Kind), p.Title, p.Active)).ToList(),
            types.Select(t =>
            {
                topicByItem.TryGetValue(t.Id, out var topic);
                return new SiteTopicAdminDto(t.Id, t.Title, t.Active, topic?.Shown ?? false, topic?.Description ?? "", topic?.PatternId, topic?.SortOrder ?? 0,
                    topic is null ? [] : media.Where(m => m.Purpose == SiteMediaPurpose.Sample && m.SiteTopicId == topic.Id).Select(m => m.PublicId).ToList());
            }).ToList(),
            locations.Select(l =>
            {
                profiles.TryGetValue(l.Id, out var p);
                return new SiteLocationAdminDto(l.Id, l.Title, l.Active, p?.City ?? "", p?.Address ?? "");
            }).ToList(),
            halls.Select(h => new SiteHallAdminDto(h.Id, h.Title, h.Active, h.ParentId,
                hallTopics.Where(x => x.HallId == h.Id && itemByTopic.ContainsKey(x.SiteTopicId))
                    .Select(x => new SiteHallTopicAdminDto(itemByTopic[x.SiteTopicId], x.Active, x.PatternOverrideId, x.SlotMinutes)).ToList())).ToList(),
            media.Where(m => m.Purpose == SiteMediaPurpose.Logo).Select(m => (Guid?)m.PublicId).FirstOrDefault()));
    }
}

/// <summary>Every save below runs under one studio lock so two admins editing at once never create a duplicate row.</summary>
internal static class SiteCatalogSaver
{
    public const string Lock = "site-catalog";

    public static Task<Result> RunAsync(IStudioUnitOfWork uow, Func<CancellationToken, Task<Result>> work, CancellationToken cancellationToken)
        => uow.ExecuteInTransactionAsync(async ct =>
        {
            await uow.AcquireExclusiveLockAsync(Lock, ct);
            var result = await work(ct);
            if (!result.Success)
                return result;
            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? Result.Ok() : saved;
        }, cancellationToken);
}

public record SaveSitePatternCommand(long Id, string Title, bool Active) : IRequest<Result>;

public class SaveSitePatternCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveSitePatternCommand, Result>
{
    public Task<Result> Handle(SaveSitePatternCommand c, CancellationToken cancellationToken) => SiteCatalogSaver.RunAsync(uow, async ct =>
    {
        var title = c.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 59)
            return Result.Invalid("نام الگو الزامی است و حداکثر ۵۹ حرف می‌شود");
        var pattern = await uow.BookingPatterns.FirstOrDefaultAsync(x => x.Id == c.Id, ct);
        if (pattern is null)
            return Result.NotFound("الگو یافت نشد");
        pattern.Title = title;
        pattern.Active = c.Active;
        return Result.Ok();
    }, cancellationToken);
}

public record SaveSiteTopicCommand(long ItemId, bool Shown, string Description, long? PatternId, short SortOrder) : IRequest<Result>;

public class SaveSiteTopicCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveSiteTopicCommand, Result>
{
    public Task<Result> Handle(SaveSiteTopicCommand c, CancellationToken cancellationToken) => SiteCatalogSaver.RunAsync(uow, async ct =>
    {
        var item = await uow.Items.AsNoTracking().FirstOrDefaultAsync(x => x.Id == c.ItemId, ct);
        var typeCheck = SiteBookingRules.CheckProjectType(item);
        if (!typeCheck.Success)
            return typeCheck;
        var description = c.Description?.Trim();
        if (description is { Length: > SiteTopic.DescriptionMaxLength })
            return Result.Invalid($"توضیح حداکثر {SiteTopic.DescriptionMaxLength} حرف می‌شود");
        if (c.PatternId is { } pid && !await uow.BookingPatterns.AnyAsync(x => x.Id == pid, ct))
            return Result.Invalid(SiteBookingRules.PatternMustBelongToStudio);
        if (c.Shown && c.PatternId is null)
            return Result.Invalid("برای نمایش نوع عکاسی روی سایت یک الگوی فرم انتخاب کنید");

        var topic = await uow.SiteTopics.FirstOrDefaultAsync(x => x.ItemId == c.ItemId, ct);
        if (topic is null)
        {
            topic = new SiteTopic { ItemId = c.ItemId };
            uow.SiteTopics.Add(topic);
        }
        topic.Shown = c.Shown;
        topic.Description = string.IsNullOrEmpty(description) ? null : description;
        topic.PatternId = c.PatternId;
        topic.SortOrder = c.SortOrder;
        return Result.Ok();
    }, cancellationToken);
}

public record SaveSiteLocationCommand(long ItemId, string City, string Address) : IRequest<Result>;

public class SaveSiteLocationCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveSiteLocationCommand, Result>
{
    public Task<Result> Handle(SaveSiteLocationCommand c, CancellationToken cancellationToken) => SiteCatalogSaver.RunAsync(uow, async ct =>
    {
        var item = await uow.Items.AsNoTracking().FirstOrDefaultAsync(x => x.Id == c.ItemId, ct);
        var check = SiteBookingRules.CheckLocation(item);
        if (!check.Success)
            return check;
        var text = SiteBookingRules.CheckLocationText(c.City, c.Address);
        if (!text.Success)
            return text;
        var profile = await uow.LocationProfiles.FirstOrDefaultAsync(x => x.ItemId == c.ItemId, ct);
        if (profile is null)
        {
            profile = new LocationProfile { ItemId = c.ItemId };
            uow.LocationProfiles.Add(profile);
        }
        profile.City = c.City.Trim();
        profile.Address = c.Address.Trim();
        return Result.Ok();
    }, cancellationToken);
}

public record SaveSiteHallTopicCommand(long HallId, long TopicItemId, bool Active, long? PatternOverrideId, int? SlotMinutes) : IRequest<Result>;

public class SaveSiteHallTopicCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveSiteHallTopicCommand, Result>
{
    public Task<Result> Handle(SaveSiteHallTopicCommand c, CancellationToken cancellationToken) => SiteCatalogSaver.RunAsync(uow, async ct =>
    {
        var hall = await uow.Items.AsNoTracking().FirstOrDefaultAsync(x => x.Id == c.HallId, ct);
        var hallCheck = SiteBookingRules.CheckHall(hall);
        if (!hallCheck.Success)
            return hallCheck;
        var slot = SiteBookingRules.CheckSlotMinutes(c.SlotMinutes);
        if (!slot.Success)
            return slot;
        var topic = await uow.SiteTopics.FirstOrDefaultAsync(x => x.ItemId == c.TopicItemId, ct);
        if (topic is null)
            return Result.Invalid("ابتدا نوع عکاسی را برای سایت تنظیم کنید");
        if (c.PatternOverrideId is { } pid && !await uow.BookingPatterns.AnyAsync(x => x.Id == pid, ct))
            return Result.Invalid(SiteBookingRules.PatternMustBelongToStudio);

        var row = await uow.HallTopics.FirstOrDefaultAsync(x => x.HallId == c.HallId && x.SiteTopicId == topic.Id, ct);
        if (row is null)
        {
            row = new HallTopic { HallId = c.HallId, SiteTopicId = topic.Id };
            uow.HallTopics.Add(row);
        }
        row.Active = c.Active;
        row.PatternOverrideId = c.PatternOverrideId;
        row.SlotMinutes = c.SlotMinutes;
        return Result.Ok();
    }, cancellationToken);
}

public record UploadSiteMediaCommand(SiteMediaPurpose Purpose, long? TopicItemId, byte[] Content) : IRequest<Result<Guid>>;
public record DeleteSiteMediaCommand(Guid PublicId) : IRequest<Result>;

public class UploadSiteMediaCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UploadSiteMediaCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UploadSiteMediaCommand c, CancellationToken cancellationToken)
    {
        var checkedType = SiteMediaRules.Check(c.Content);
        if (!checkedType.Success)
            return Result<Guid>.Invalid(checkedType.Message);
        if (!Enum.IsDefined(c.Purpose))
            return Result<Guid>.Invalid("نوع تصویر معتبر نیست");

        var id = Guid.NewGuid();
        var result = await SiteCatalogSaver.RunAsync(uow, async ct =>
        {
            long? topicId = null;
            if (c.Purpose == SiteMediaPurpose.Sample)
            {
                topicId = await uow.SiteTopics.Where(x => x.ItemId == c.TopicItemId).Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
                if (topicId is null)
                    return Result.Invalid("ابتدا نوع عکاسی را برای سایت تنظیم کنید");
                var count = await uow.SiteMedias.CountAsync(x => x.Purpose == SiteMediaPurpose.Sample && x.SiteTopicId == topicId, ct);
                var limit = SiteMediaRules.CheckSampleCount(count);
                if (!limit.Success)
                    return limit;
            }
            else
            {
                // One logo: the new one replaces the old.
                uow.SiteMedias.RemoveRange(await uow.SiteMedias.Where(x => x.Purpose == SiteMediaPurpose.Logo).ToListAsync(ct));
            }
            uow.SiteMedias.Add(new SiteMedia
            {
                PublicId = id, Purpose = c.Purpose, SiteTopicId = topicId, ContentType = checkedType.Data, Size = c.Content.Length,
                Content = c.Content, CreatedUtc = DateTime.UtcNow
            });
            return Result.Ok();
        }, cancellationToken);
        return result.Success ? Result<Guid>.Ok(id) : Result<Guid>.Failed(result.Message);
    }
}

public class DeleteSiteMediaCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteSiteMediaCommand, Result>
{
    public Task<Result> Handle(DeleteSiteMediaCommand c, CancellationToken cancellationToken) => SiteCatalogSaver.RunAsync(uow, async ct =>
    {
        var media = await uow.SiteMedias.FirstOrDefaultAsync(x => x.PublicId == c.PublicId, ct);
        if (media is null || media.Purpose == SiteMediaPurpose.Retired)
            return Result.NotFound(SiteMediaMessages.NotFound);
        var chosen = media.Purpose == SiteMediaPurpose.Sample && await uow.BookingRequests.AnyAsync(x => x.SampleMediaId == media.Id, ct);
        if (SiteMediaRules.RetiresInsteadOfDelete(media.Purpose, chosen))
            media.Purpose = SiteMediaPurpose.Retired;
        else
            uow.SiteMedias.Remove(media);
        return Result.Ok();
    }, cancellationToken);
}

internal static class SiteMediaMessages
{
    public const string NotFound = "تصویر یافت نشد";
}

/// <summary>A picture of the site for the settings page. Unlike the public one it also works while the site is switched off.</summary>
public record GetSiteMediaAdminQuery(Guid PublicId) : IRequest<Result<SiteMediaFile>>;

public class GetSiteMediaAdminQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteMediaAdminQuery, Result<SiteMediaFile>>
{
    public async Task<Result<SiteMediaFile>> Handle(GetSiteMediaAdminQuery q, CancellationToken ct)
    {
        var file = await uow.SiteMedias.AsNoTracking().Where(x => x.PublicId == q.PublicId).Select(x => new SiteMediaFile(x.ContentType, x.Content)).FirstOrDefaultAsync(ct);
        return file is null ? Result<SiteMediaFile>.NotFound(SiteMediaMessages.NotFound) : Result<SiteMediaFile>.Ok(file);
    }
}
