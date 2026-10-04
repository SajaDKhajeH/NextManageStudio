using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Queries.GetAllProjects;

public class GetAllProjectsQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetAllProjectsQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllProjectsQuery request, CancellationToken ct)
    {
        var projects = await uow.Projects
            .Include(x => x.Family)
            .Include(x => x.ProjectProjectTypes)
                .ThenInclude(x => x.ProjectType)
            .Where(x => x.FamilyId == request.FamilyId)
            .Select(x => new ItemComboBoxDto
            {
                Id = x.Id,
                Title = $"{x.Family.Title}({string.Join("-", x.ProjectProjectTypes.Select(t => t.ProjectType.Title))})",
            }).ToListAsync(ct);
        return projects;
    }
}
