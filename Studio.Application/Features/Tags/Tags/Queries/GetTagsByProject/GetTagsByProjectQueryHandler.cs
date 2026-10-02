namespace Studio.Application.Features.Tags.Tags.Queries.GetTagsByProject;

public class GetTagsByProjectQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTagsByProjectQuery, List<ProjectTagDto>>
{
    public async Task<List<ProjectTagDto>> Handle(GetTagsByProjectQuery request, CancellationToken ct)
    {
        return await uow.ProjectTags
            .AsNoTracking()
            .Where(x => x.ProjectId == request.ProjectId)
            .OrderBy(x => x.Tag.Group.Priority)
            .ThenBy(x => x.Tag.Priority)
            .Select(x => new ProjectTagDto
            {
                TagId = x.TagId,
                TagTitle = x.Tag.Title,
                TagPriority = x.Tag.Priority,
                GroupId = x.Tag.GroupId,
                GroupTitle = x.Tag.Group.Title,
                GroupColor = x.Tag.Group.Color
            })
            .ToListAsync(ct);
    }
}
