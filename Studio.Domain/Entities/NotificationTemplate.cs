namespace Studio.Domain.Entities;

public class NotificationTemplate
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Title { get; set; }
    public string TemplateText { get; set; }
    public string DescForUser { get; set; }
    public string Keywords { get; set; }
    public string Key { get; set; }
    public bool SendToMother { get; set; }
    public bool SendToFather { get; set; }
    public int SendDaysToEvent { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
}
