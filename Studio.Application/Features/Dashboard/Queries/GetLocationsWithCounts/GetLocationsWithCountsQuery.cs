using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Dashboard.Queries.GetLocationsWithCounts;

public class LocationWithCountDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public int Count { get; set; }
}

public record GetLocationsWithCountsQuery(List<string> Dates) : IRequest<List<LocationWithCountDto>>;

public class GetLocationsWithCountsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetLocationsWithCountsQuery, List<LocationWithCountDto>>
{
    public async Task<List<LocationWithCountDto>> Handle(GetLocationsWithCountsQuery request, CancellationToken ct)
    {
        var dates = request.Dates ?? new List<string>();
        dates = dates.Select(x => new PersianDate(x).Date).ToList();

        var locationCategory = (short)Categories.Location;

        return await uow.Items
            .Where(x => x.Active && x.CategoryId == locationCategory)
            .OrderBy(x => x.Priority)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => new LocationWithCountDto
            {
                Id = x.Id,
                Title = x.Title,
                Count = uow.Schedules.Count(s =>
                    !s.IsCanceled &&
                    s.HallId != null &&
                    s.Hall.ParentId == x.Id &&
                    dates.Contains(s.Date))
            }).ToListAsync(ct);
    }
}
