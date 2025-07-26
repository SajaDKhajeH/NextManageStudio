namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class GetAllSchedulesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSchedulesQuery, List<SchedulesViewModel>>
{
    public async Task<List<SchedulesViewModel>> Handle(GetAllSchedulesQuery request, CancellationToken cancellationToken)
    {
        var data = await uow.Schedules
            .Where(x => x.MiladiDate.Date == request.Date.Date)
            .Select(x => new SchedulesViewModel
            {
                Id = x.Id,
                Desc = x.Description,
                Date = x.Date,
                BedPrice = 1000,
                Duration = x.Duration,
                PhotographerId = x.PhotographerId,
                PhotographerName = x.Photographer == null ? "" : $"{x.Photographer.FirstName} {x.Photographer.LastName}",
                FamilyId = x.FamilyId,
                FamilyTitle = x.Family.Title,
                LocationId = x.LocationId,
                LocationTitle = x.Location == null ? "" : x.Location.Title,
                TurnId = x.PhotoTopicId,
                TurnTitle = x.PhotoTopic.Title,
                Time = x.Time,
                ProjectId = x.ProjectId,
                ProjectTitle = x.Project == null ? "" : x.Project.Title
            }).ToListAsync(cancellationToken);
        return data;
    }
}
