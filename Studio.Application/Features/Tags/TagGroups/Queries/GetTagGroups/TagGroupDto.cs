using Studio.Domain.Enums;

namespace Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroups;

public class TagGroupDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Color { get; set; }
    public short Priority { get; set; }
    public int TagCount { get; set; }
    public TagGroupTypes TagGroupType { get; set; }
}
