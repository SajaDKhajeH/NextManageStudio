namespace Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroups;

public class GetTagGroupsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTagGroupsQuery, List<TagGroupDto>>
{
    public async Task<List<TagGroupDto>> Handle(GetTagGroupsQuery request, CancellationToken ct)
    {
        return await uow.TagGroups
            .AsNoTracking()
            .OrderBy(x => x.Priority)
            .Select(x => new TagGroupDto
            {
                Id = x.Id,
                Title = x.Title,
                Color = x.Color,
                Priority = x.Priority,
                TagCount = x.Tags.Count,
                TagGroupType = x.TagGroupType
            })
            .ToListAsync(ct);
    }
}
