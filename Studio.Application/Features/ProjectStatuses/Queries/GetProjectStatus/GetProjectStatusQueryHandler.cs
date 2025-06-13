namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatus;

public class GetProjectStatusQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProjectStatusQuery, Result<GetProjectStatusDto>>
{
    public async Task<Result<GetProjectStatusDto>> Handle(GetProjectStatusQuery request, CancellationToken cancellationToken)
    {
        var projectStatus = await uow.ProjectStatuses
        .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (projectStatus == null)
        {
            return Result<GetProjectStatusDto>.Failed("وضعیتی با این شناسه یافت نشد!");
        }

        var p = new GetProjectStatusDto
        {
            Id = projectStatus.Id,
            Title = projectStatus.Title,
            Active = projectStatus.Active,
            Description = projectStatus.Description,
            Priority = projectStatus.Priority,
            Step = ((byte)projectStatus.StepKey)
        };
        return Result<GetProjectStatusDto>.Ok(p);
    }
}
