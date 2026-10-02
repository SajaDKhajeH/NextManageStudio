namespace Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroup;

public record GetTagGroupQuery(long Id) : IRequest<Result<TagGroupDetailDto>>;
