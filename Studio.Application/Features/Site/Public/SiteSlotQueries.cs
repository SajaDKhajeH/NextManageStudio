using System.Globalization;
using Studio.Application.Features.Site.Capacity;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Public;

/// <summary>"open" = free times left, "full" = times exist and all are taken, "closed" = nothing to book. Never colour alone.</summary>
public sealed record SiteCalendarDayDto(string Date, int Free, string State);

public sealed record SiteSlotDto(string Start, string End, bool Free);

/// <summary>A shift of the day (<c>HH:mm</c>) and its slots, so the site can show the times shift by shift.</summary>
public sealed record SiteShiftDto(string Start, string End, List<SiteSlotDto> Slots);

/// <summary><see cref="Slots"/> = every slot of the day (all shifts); <see cref="Shifts"/> = the same slots grouped by shift.</summary>
public sealed record SiteSlotsDto(string Date, List<SiteSlotDto> Slots, List<SiteShiftDto> Shifts);

/// <summary>The hall and type a customer asks times for, accepted only when the studio really offers them.</summary>
internal static class SiteOffering
{
    public const string NotOffered = "این نوع عکاسی در این سالن قابل رزرو نیست";

    public sealed record Offered(SiteTopic Topic, HallTopic HallTopic, BookingPattern Pattern, Item Hall, long LocationId);

    public static async Task<Result<Offered>> FindAsync(IStudioUnitOfWork uow, long topicItemId, long hallId, CancellationToken ct)
    {
        if (!await SiteGate.IsOpenAsync(uow, ct))
            return Result<Offered>.NotFound(SiteGate.Closed);

        var topic = await uow.SiteTopics.AsNoTracking().FirstOrDefaultAsync(x => x.ItemId == topicItemId, ct);
        var hallTopic = topic is null ? null
            : await uow.HallTopics.AsNoTracking().FirstOrDefaultAsync(x => x.SiteTopicId == topic.Id && x.HallId == hallId, ct);
        var patterns = await SiteCatalogLoader.PatternsAsync(uow, ct);
        if (topic is null || hallTopic is null || !SiteBookingRules.IsHallOffered(topic, hallTopic, patterns))
            return Result<Offered>.NotFound(NotOffered);

        var hall = await uow.Items.AsNoTracking().FirstOrDefaultAsync(
            x => x.Id == hallId && x.CategoryId == (short)Categories.Hall && x.Active && x.ParentId != null, ct);
        var projectType = await uow.Items.AsNoTracking().AnyAsync(x => x.Id == topicItemId && x.Active, ct);
        var location = hall is null ? null : await uow.LocationProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.ItemId == hall.ParentId, ct);
        var locationActive = hall is not null && await uow.Items.AsNoTracking().AnyAsync(x => x.Id == hall.ParentId && x.Active, ct);
        if (hall is null || !projectType || !locationActive || !SiteBookingRules.IsLocationComplete(location))
            return Result<Offered>.NotFound(NotOffered);

        return Result<Offered>.Ok(new Offered(topic, hallTopic, SiteBookingRules.EffectivePattern(topic, hallTopic, patterns), hall, hall.ParentId.Value));
    }
}

/// <summary>Capacity of every day of a Persian month for one hall and type.</summary>
public record GetSiteCalendarQuery(long TopicId, long HallId, int Year, int Month) : IRequest<Result<List<SiteCalendarDayDto>>>;

public class GetSiteCalendarQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteCalendarQuery, Result<List<SiteCalendarDayDto>>>
{
    public async Task<Result<List<SiteCalendarDayDto>>> Handle(GetSiteCalendarQuery request, CancellationToken ct)
    {
        if (request.Year is < 1300 or > 1700 || request.Month is < 1 or > 12)
            return Result<List<SiteCalendarDayDto>>.Invalid("ماه نامعتبر است");

        var offered = await SiteOffering.FindAsync(uow, request.TopicId, request.HallId, ct);
        if (!offered.Success)
            return offered.Failed<List<SiteCalendarDayDto>>();

        var calendar = new PersianCalendar();
        var days = calendar.GetDaysInMonth(request.Year, request.Month);
        var first = DateOnly.FromDateTime(calendar.ToDateTime(request.Year, request.Month, 1, 0, 0, 0, 0));
        var capacity = await SiteCapacityLoader.BuildAsync(uow, [request.HallId], first, first.AddDays(days - 1), DateTime.Now, DateTime.UtcNow, ct);

        var result = new List<SiteCalendarDayDto>(days);
        for (var i = 0; i < days; i++)
        {
            var date = first.AddDays(i);
            var slots = capacity.Slots(request.HallId, date, offered.Data.HallTopic.SlotMinutes);
            var free = slots.Count(s => s.Free);
            result.Add(new SiteCalendarDayDto(date.ToDateTime(TimeOnly.MinValue).ToShamsi(), free,
                slots.Count == 0 ? "closed" : free == 0 ? "full" : "open"));
        }
        return Result<List<SiteCalendarDayDto>>.Ok(result);
    }
}

/// <summary>The times of one day for one hall and type, each free or taken (never by whom).</summary>
public record GetSiteSlotsQuery(long TopicId, long HallId, string Date) : IRequest<Result<SiteSlotsDto>>;

public class GetSiteSlotsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteSlotsQuery, Result<SiteSlotsDto>>
{
    public async Task<Result<SiteSlotsDto>> Handle(GetSiteSlotsQuery request, CancellationToken ct)
    {
        var persian = new Studio.Domain.ValueObjects.PersianDate(request.Date);
        if (!persian.HasDate || !persian.IsValidDate)
            return Result<SiteSlotsDto>.Invalid("تاریخ نامعتبر است");

        var offered = await SiteOffering.FindAsync(uow, request.TopicId, request.HallId, ct);
        if (!offered.Success)
            return offered.Failed<SiteSlotsDto>();

        var date = persian.MiladiDateOnly;
        var capacity = await SiteCapacityLoader.BuildAsync(uow, [request.HallId], date, date, DateTime.Now, DateTime.UtcNow, ct);
        var shifts = capacity.ShiftSlots(request.HallId, date, offered.Data.HallTopic.SlotMinutes)
            .Select(sh => new SiteShiftDto(sh.Start.ToString(@"hh\:mm"), sh.End.ToString(@"hh\:mm"),
                sh.Slots.Select(s => new SiteSlotDto(s.Start.ToString(@"hh\:mm"), s.End.ToString(@"hh\:mm"), s.Free)).ToList()))
            .ToList();
        return Result<SiteSlotsDto>.Ok(new SiteSlotsDto(persian.Date, shifts.SelectMany(s => s.Slots).ToList(), shifts));
    }
}
