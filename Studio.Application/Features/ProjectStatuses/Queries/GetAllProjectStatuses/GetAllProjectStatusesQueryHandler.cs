using Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatuses;

namespace Studio.Application.Features.ProjectStatuses.Queries.GetAllProjectStatuses;

public class GetAllProjectStatusesQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetAllProjectStatusesQuery, List<GetProjectStatusesDto>>
{
    public async Task<List<GetProjectStatusesDto>> Handle(GetAllProjectStatusesQuery request, CancellationToken ct)
    {
        var items = await uow.ProjectStatuses
            .Where(x => x.Active)
            .OrderBy(x => x.Priority)
        .Select(x => new GetProjectStatusesDto
        {
            Id = x.Id,
            Title = x.Title,
            Priority = x.Priority,
            Color = x.Color,
            Failed = x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished,
            IsSuccess = x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished
        }).ToListAsync(ct);

        return items;
    }
}
