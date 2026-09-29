namespace Studio.Application.Features.Tags.Tags.Queries.GetTagsByFamily;

public class FamilyTagDto
{
    public long TagId { get; set; }
    public string TagTitle { get; set; }
    public short TagPriority { get; set; }
    public long GroupId { get; set; }
    public string GroupTitle { get; set; }
    public string GroupColor { get; set; }
}
