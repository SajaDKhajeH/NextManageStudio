namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public class GetItemDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
    public string NotificationTemplateText { get; set; }
    public string Desc { get; set; }
}
