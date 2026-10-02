namespace Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroup;

public class GetTagGroupQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTagGroupQuery, Result<TagGroupDetailDto>>
{
    public async Task<Result<TagGroupDetailDto>> Handle(GetTagGroupQuery request, CancellationToken ct)
    {
        var tagGroup = await uow.TagGroups
            .AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new TagGroupDetailDto
            {
                Id = x.Id,
                Title = x.Title,
                Color = x.Color,
                Priority = x.Priority,
                TagGroupType = x.TagGroupType,
                Tags = x.Tags.OrderBy(t => t.Priority).Select(t => new TagGroupDetailTagDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Priority = t.Priority
                }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (tagGroup is null)
            return Result<TagGroupDetailDto>.Failed("گروه تگ یافت نشد");

        return Result<TagGroupDetailDto>.Ok(tagGroup);
    }
}
