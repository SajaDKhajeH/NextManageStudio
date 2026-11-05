namespace Studio.Domain.Entities;

/// <summary>
/// Per-project-type override of a global <see cref="NotificationTemplate"/> (same <see cref="Key"/>).
/// When a schedule/project has a project type with an override, the override's text, recipients and
/// on/off switch are used; timing and priority still come from the global template.
/// </summary>
public class ProjectTypeNotificationTemplate : BaseEntity
{
    /// <summary>Project type (<see cref="Item"/> of category ProjectType).</summary>
    public long ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }

    /// <summary>Key of the global template being overridden (see <c>NotificationTemplateKeys</c>).</summary>
    public string Key { get; set; }

    public string TemplateText { get; set; }

    /// <summary>Whether this message is sent at all for this project type.</summary>
    public bool Active { get; set; }

    public bool SendToMother { get; set; }
    public bool SendToFather { get; set; }
}
