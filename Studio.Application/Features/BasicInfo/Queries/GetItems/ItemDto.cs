namespace Studio.Application.Features.BasicInfo.Queries.GetItems;

public class ItemDto 
{
    public Guid Id { get; set; }
    public Guid? NotificationTemplateId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public short Priority { get; set; }
}
