using Studio.Domain.Enums;

namespace Studio.Application.Features.Dashboard.Queries.GetLocationsWithCounts;

public class GetScheduleFamilyInfoDto
{
    public long ScheduleId { get; set; }
    public string FatherMobile { get; set; }
    public string MotherMobile { get; set; }
    public string CreatorName { get; set; }
    public List<GetScheduleFamilyChildrenInfoDto> Children { get; set; }
}
public class GetScheduleFamilyChildrenInfoDto
{
    public string GenderText { get; set; }
    public string FirstName { get; set; }
    public string BirthDate { get; set; }
}

public record GetScheduleFamilyInfoQuery(List<long> ScheduleIds) : IRequest<List<GetScheduleFamilyInfoDto>>;

public class GetScheduleFamilyInfoDtoHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetScheduleFamilyInfoQuery, List<GetScheduleFamilyInfoDto>>
{
    public async Task<List<GetScheduleFamilyInfoDto>> Handle(GetScheduleFamilyInfoQuery request, CancellationToken ct)
    {
        var scheduleIds = request.ScheduleIds;
        var families = await uow.Schedules
            .Include(x => x.Family)
            .ThenInclude(x => x.Father)
            .Include(x => x.Family)
            .ThenInclude(x => x.Mother)
            .Include(x => x.Family)
            .ThenInclude(x => x.Children)
            .Include(x => x.CreatedBy)
            .Where(x => scheduleIds.Contains(x.Id))
            .Select(x => new GetScheduleFamilyInfoDto
            {
                FatherMobile = x.Family.Father != null ? x.Family.Father.Mobile : "",
                MotherMobile = x.Family.Mother != null ? x.Family.Mother.Mobile : "",
                ScheduleId = x.Id,
                CreatorName = x.CreatedBy != null ? x.CreatedBy.FirstName + " " + x.CreatedBy.LastName : "",
                Children = x.Family.Children.Select(c => new GetScheduleFamilyChildrenInfoDto
                {
                    FirstName = c.FirstName,
                    BirthDate = c.BirthDate,
                    GenderText = c.Gender == Gender.Male ? "پسر" : "دختر"
                }).ToList()
            }).ToListAsync(ct);
        return families;
    }
}

