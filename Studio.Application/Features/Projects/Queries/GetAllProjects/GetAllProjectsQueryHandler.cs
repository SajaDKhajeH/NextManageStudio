using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Queries.GetAllProjects;

public class GetAllProjectsQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetAllProjectsQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllProjectsQuery request, CancellationToken cancellationToken = default)
    {
        var projects = await uow.Projects
            .Select(x => new ItemComboBoxDto
            {
                Id = x.Id,
                Title = x.Title
            }).ToListAsync(cancellationToken);
        return projects;
    }
}
