namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;

public class GetTemplatesDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string TemplateText { get; set; }
    public string KeyWords { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
    public bool Active { get; set; }
}
