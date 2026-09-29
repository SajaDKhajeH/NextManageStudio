namespace Studio.Application.Features.Tags.Tags.Queries.GetTags;

public class GetTagsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTagsQuery, List<TagDto>>
{
    public async Task<List<TagDto>> Handle(GetTagsQuery request, CancellationToken ct)
    {
        var query = uow.Tags.AsNoTracking().AsQueryable();

        if (request.TagGroupType.HasValue)
            query = query.Where(x => x.Group.TagGroupType == request.TagGroupType);

        if (request.GroupId.HasValue)
            query = query.Where(x => x.GroupId == request.GroupId);

        return await query
            .OrderBy(x => x.Group.Priority)
            .ThenBy(x => x.Priority)
            .Select(x => new TagDto
            {
                Id = x.Id,
                Title = x.Title,
                Priority = x.Priority,
                GroupId = x.GroupId,
                GroupTitle = x.Group.Title,
                GroupColor = x.Group.Color
            })
            .ToListAsync(ct);
    }
}
