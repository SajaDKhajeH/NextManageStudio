using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

public class GetAllSchedulesOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSchedulesOfProjectQuery, List<SchedulesOfProjectViewModel>>
{
    public async Task<List<SchedulesOfProjectViewModel>> Handle(GetAllSchedulesOfProjectQuery request, CancellationToken cancellationToken)
    {
        var schedulesQuery = uow.Schedules.AsQueryable();
        if (request.ProjectId.HasValue)
        {
            schedulesQuery = schedulesQuery.Where(x => x.ProjectId != null && x.ProjectId == request.ProjectId);
        }
        else
        {
            schedulesQuery = schedulesQuery.Where(x => x.Id == request.ScheduleId);
        }
        var data = await schedulesQuery
            .Join(uow.Users, s => s.CreatedById, u => u.Id, (s, u) => new { S = s, U = u })
            .Select(x => new SchedulesOfProjectViewModel
            {
                Id = x.S.Id,
                Date = x.S.Date,
                Time = x.S.Time,
                CancelDesc = x.S.CancelDesc,
                CancelCauseId = x.S.CancelCauseId,
                IsCancel = x.S.IsCanceled,
                CreationDateTime = x.S.CreationTime.ToShamsiWithTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}"
            }).ToListAsync(cancellationToken);
        return data;
    }
}
