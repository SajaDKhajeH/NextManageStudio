using Studio.Domain.Enums;

namespace Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroup;

public class TagGroupDetailDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Color { get; set; }
    public short Priority { get; set; }
    public TagGroupTypes TagGroupType { get; set; }
    public List<TagGroupDetailTagDto> Tags { get; set; }
}

public class TagGroupDetailTagDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public short Priority { get; set; }
}
