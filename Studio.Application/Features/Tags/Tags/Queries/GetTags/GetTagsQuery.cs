using Studio.Domain.Enums;

namespace Studio.Application.Features.Tags.Tags.Queries.GetTags;

public record GetTagsQuery(long? GroupId = null, TagGroupTypes? TagGroupType = null) : IRequest<List<TagDto>>;
