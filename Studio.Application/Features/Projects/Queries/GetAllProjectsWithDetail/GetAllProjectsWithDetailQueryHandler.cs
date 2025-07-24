namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllProjectsWithDetailQuery, Result<List<GetAllProjectsWithDetailDto>>>
{
    public async Task<Result<List<GetAllProjectsWithDetailDto>>> Handle(GetAllProjectsWithDetailQuery request, CancellationToken cancellationToken)
    {
        var projectsQuery = uow.Projects.AsQueryable();

        var projects = await projectsQuery.Select(x => new GetAllProjectsWithDetailDto
        {
            Id = x.Id,
            Title = x.Title,
            Family = x.Family.Title,
            Urgent = x.IsForce,
            DebtAmount = 6500000,
            Debt = true,
            Date = x.StartDate
        }).ToListAsync(cancellationToken);

        return Result<List<GetAllProjectsWithDetailDto>>.Ok(projects);
    }
}
