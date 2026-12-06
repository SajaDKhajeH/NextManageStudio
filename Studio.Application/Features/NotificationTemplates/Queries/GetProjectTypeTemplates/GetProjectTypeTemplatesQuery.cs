namespace Studio.Application.Features.NotificationTemplates.Queries.GetProjectTypeTemplates;

/// <summary>All customizable appointment messages as they currently apply to one project type.</summary>
public class GetProjectTypeTemplatesQuery : IRequest<Result<ProjectTypeTemplatesDto>>
{
    public long ProjectTypeId { get; set; }
}

public class ProjectTypeTemplatesDto
{
    public long ProjectTypeId { get; set; }
    public string ProjectTypeTitle { get; set; }
    public List<ProjectTypeTemplateDto> Templates { get; set; } = [];
}

public class ProjectTypeTemplateDto
{
    /// <summary>Template key (see <c>PerProjectTypeTemplateKeys</c>).</summary>
    public string Key { get; set; }
    public string Title { get; set; }

    /// <summary>Only the text is configurable (deposit follow-ups): always on, recipients chosen in the payment popup.</summary>
    public bool IsTextOnly { get; set; }

    /// <summary>Placeholders the sender replaces for this message, e.g. <c>{{عنوان خانواده}}</c>.</summary>
    public List<string> Keywords { get; set; } = [];

    /// <summary>Effective values: the project-type override if <see cref="IsCustomized"/>, otherwise the global template.</summary>
    public bool Active { get; set; }
    public bool SendToMother { get; set; }
    public bool SendToFather { get; set; }
    public string Text { get; set; }

    /// <summary>True for messages whose send time is configurable (hours before the appointment).</summary>
    public bool CanSetSendHoursToEvent { get; set; }
    /// <summary>Effective hours before the appointment (override, else global). Meaningful when <see cref="CanSetSendHoursToEvent"/>.</summary>
    public int SendHoursToEvent { get; set; }

    /// <summary>True when this project type has its own override for the message.</summary>
    public bool IsCustomized { get; set; }
}
