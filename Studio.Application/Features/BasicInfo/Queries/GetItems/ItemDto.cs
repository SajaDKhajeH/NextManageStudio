namespace Studio.Application.Features.BasicInfo.Queries.GetItems;

public class ItemDto
{
    public long Id { get; set; }
    public long? NotificationTemplateId { get; set; }
    public long? PreStepNotificationTemplateId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public bool NotificationActive { get; set; }
    public short Priority { get; set; }
    public string Color { get; set; }
    /// <summary>The first active step of a preparation board: it has no customer SMS.</summary>
    public bool IsFirstStep { get; set; }
}
