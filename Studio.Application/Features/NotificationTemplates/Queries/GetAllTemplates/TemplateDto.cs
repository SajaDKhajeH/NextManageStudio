namespace Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;

public class TemplateDto
{
    public string Title { get; set; }
    public string TemplateText { get; set; }
    public string KeyWords { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
}
