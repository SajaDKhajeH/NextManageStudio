namespace Studio.Application.Features.Holidays.Queries.GetHolidays;

public class HolidayDto
{
    public long Id { get; set; }
    public string Date { get; set; }
    public string Description { get; set; }
}

public record GetHolidaysQuery : IRequest<List<HolidayDto>>;

public class GetHolidaysQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetHolidaysQuery, List<HolidayDto>>
{
    public async Task<List<HolidayDto>> Handle(GetHolidaysQuery request, CancellationToken ct)
    {
        return await uow.Holidays
            .OrderBy(x => x.Date)
            .Select(x => new HolidayDto
            {
                Id = x.Id,
                Date = x.Date,
                Description = x.Description
            }).ToListAsync(ct);
    }
}
