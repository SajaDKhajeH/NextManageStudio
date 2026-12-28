namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public class GetTemplateDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string TemplateText { get; set; }
    public string Keywords { get; set; }
    public string DescForUser { get; set; }
    public bool SendToMother { get; set; }
    public bool SendToFather { get; set; }
    public int SendDaysToEvent { get; set; }
    public int SendHoursToEvent { get; set; }
    public bool CanSetSendDaysToEvent { get; set; }
    /// <summary>Upper limit of <see cref="SendDaysToEvent"/>; null = no limit.</summary>
    public int? MaxSendDaysToEvent { get; set; }
    public bool CanSetSendHoursToEvent { get; set; }
    public bool CanSendToParent { get; set; }
    public bool SendBeforeEvent { get; set; }
    public int Priority { get; set; }
    public bool HidePriority { get; set; }
    public bool Active { get; set; }
    public long[] Users { get; set; }
}
