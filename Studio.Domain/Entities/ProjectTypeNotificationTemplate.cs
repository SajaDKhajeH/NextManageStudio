namespace Studio.Domain.Entities;

/// <summary>
/// Override of a global <see cref="NotificationTemplate"/> for a Schedule's PhotoTopicId (same <see cref="Key"/>).
/// ProjectTypeId is the legacy settings/table name for the Item selected as the booking's photo topic;
/// it is not resolved from Project.ProjectProjectTypes. The reminder lead time (SendHoursToEvent) can be overridden; other timing/SMS-channel settings remain global.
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

    /// <summary>
    /// How many hours before the appointment the message is sent. Used by the appointment reminder only;
    /// <c>null</c> = inherit <see cref="NotificationTemplate.SendHoursToEvent"/> of the global template.
    /// </summary>
    public int? SendHoursToEvent { get; set; }
}
