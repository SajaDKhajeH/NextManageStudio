using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class GetAllSchedulesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSchedulesQuery, List<SchedulesViewModel>>
{
    public async Task<List<SchedulesViewModel>> Handle(GetAllSchedulesQuery request, CancellationToken ct)
    {
        var data = await uow.Schedules
            .Include(x => x.Transactions)
            .Where(x => !x.IsCanceled)
            .Where(x => x.MiladiDate.Date == request.Date.Date)
            .Select(x => new SchedulesViewModel
            {
                Id = x.Id,
                Desc = x.Description,
                Date = x.Date,
                BedPrice = 0,
                Duration = x.Duration,
                FamilyId = x.FamilyId,
                FamilyTitle = x.Family.Title,
                LocationId = x.LocationId,
                LocationTitle = x.Location == null ? "" : x.Location.Title,
                TurnId = x.PhotoTopicId,
                TurnTitle = x.PhotoTopic.Title,
                Time = x.Time,
                ProjectId = x.ProjectId,
                ProjectTitle = x.Project == null ? "" : x.Project.Title,
                PaidPriceInfo = x.Transactions == null ? "" : x.Transactions.Sum(x => x.BesPrice).ToString("N0").ToPersianNumber()
            }).ToListAsync(ct);
        return data;
    }
}
