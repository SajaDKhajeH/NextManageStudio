namespace Studio.Application.Features.NotificationTemplates.Commands.SaveProjectTypeTemplates;

/// <summary>
/// Saves the appointment-message settings of one project type (one entry per message key).
/// Each entry becomes/updates a project-type override of the global template.
/// </summary>
public class SaveProjectTypeTemplatesCommand : IRequest<Result>
{
    public long ProjectTypeId { get; set; }
    public List<ProjectTypeTemplateInput> Templates { get; set; } = [];
}

public class ProjectTypeTemplateInput
{
    public string Key { get; set; }
    public bool Active { get; set; }
    public bool SendToMother { get; set; }
    public bool SendToFather { get; set; }
    public string Text { get; set; }

    /// <summary>Hours before the appointment (appointment reminder only; ignored for other keys). Null = use the global value.</summary>
    public int? SendHoursToEvent { get; set; }
}
