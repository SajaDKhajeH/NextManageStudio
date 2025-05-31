namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public class GetItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
}
