using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Dashboard.Queries.GetDayCounts;

public class DayCountDto
{
    public string Date { get; set; }
    public int Count { get; set; }
    public bool IsOff { get; set; }
}

public record GetDayCountsQuery(long HallId, List<string> Dates) : IRequest<List<DayCountDto>>;

public class GetDayCountsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetDayCountsQuery, List<DayCountDto>>
{
    public async Task<List<DayCountDto>> Handle(GetDayCountsQuery request, CancellationToken ct)
    {
        var dates = request.Dates ?? new List<string>();
        var persianDates = dates.Select(x => new PersianDate(x)).ToList();
        dates = persianDates.Select(x => x.Date).ToList();

        var counts = await uow.Schedules
            .Where(x => !x.IsCanceled && x.HallId == request.HallId && dates.Contains(x.Date))
            .GroupBy(x => x.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var miladiDatesOnly = persianDates.Select(x => x.MiladiDateOnly).ToList();
        var shiftsOff = await uow.StudioWorkDays
            // A day closed in one hall is closed for that hall only.
            .Where(x => x.HallId == request.HallId && miladiDatesOnly.Contains(x.MiladiDate))
            .Where(x => x.IsOff)
            .Select(x => x.MiladiDate)
            .ToListAsync(ct);

        return dates.Select(d => new DayCountDto
        {
            Date = d,
            Count = counts.FirstOrDefault(c => c.Date == d)?.Count ?? 0,
            IsOff = shiftsOff.Any(y => y.ToDateTime(TimeOnly.MinValue).ToShamsi() == d)
        }).ToList();
    }
}
