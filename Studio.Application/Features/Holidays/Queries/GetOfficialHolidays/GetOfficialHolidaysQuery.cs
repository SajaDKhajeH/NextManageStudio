namespace Studio.Application.Features.Holidays.Queries.GetOfficialHolidays;

/// <summary>Official holidays of every listed year; see <see cref="OfficialHolidayCatalog"/>.</summary>
public record GetOfficialHolidaysQuery : IRequest<IReadOnlyList<OfficialHoliday>>;

public class GetOfficialHolidaysQueryHandler : IRequestHandler<GetOfficialHolidaysQuery, IReadOnlyList<OfficialHoliday>>
{
    public Task<IReadOnlyList<OfficialHoliday>> Handle(GetOfficialHolidaysQuery request, CancellationToken ct)
        => Task.FromResult(OfficialHolidayCatalog.All);
}
