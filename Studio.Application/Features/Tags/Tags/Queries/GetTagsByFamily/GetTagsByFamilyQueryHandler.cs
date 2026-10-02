namespace Studio.Application.Features.Tags.Tags.Queries.GetTagsByFamily;

public class GetTagsByFamilyQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTagsByFamilyQuery, List<FamilyTagDto>>
{
    public async Task<List<FamilyTagDto>> Handle(GetTagsByFamilyQuery request, CancellationToken ct)
    {
        return await uow.FamilyTags
            .AsNoTracking()
            .Where(x => x.FamilyId == request.FamilyId)
            .OrderBy(x => x.Tag.Group.Priority)
            .ThenBy(x => x.Tag.Priority)
            .Select(x => new FamilyTagDto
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
