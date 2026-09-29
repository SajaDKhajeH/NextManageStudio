namespace Studio.Application.Features.Tags.Tags.Queries.GetTags;

public class TagDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public short Priority { get; set; }
    public long GroupId { get; set; }
    public string GroupTitle { get; set; }
    public string GroupColor { get; set; }
}
