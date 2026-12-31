namespace Studio.Domain.Entities;

public class NotificationSchedule : BaseEntity
{
    public NotificationSchedule(string entityName, long entityId, DateTime sendAt, long? templateId,
        string customTemplateText = null, string templateKey = null)
    {
        EntityName = entityName;
        EntityId = entityId;
        SendAt = sendAt;
        SentAt = null;
        TemplateId = templateId;
        CustomTemplateText = customTemplateText;
        TemplateKey = templateKey;
    }

    /// <summary>
    /// Appointment (Schedule) message. It is identified by <see cref="TemplateKey"/> only: the text, recipients and on/off
    /// are read at send time from the settings of the appointment's photo topic (<c>ProjectTypeNotificationTemplate</c>),
    /// never from the global <see cref="NotificationTemplate"/> table.
    /// </summary>
    public static NotificationSchedule ForSchedule(long scheduleId, string key, DateTime sendAt, string customTemplateText = null)
        => new(nameof(Schedule), scheduleId, sendAt, null, customTemplateText, key);

    /// <summary>Stable identity of a staged change; null for legacy queue rows.</summary>
    public Guid? OperationId { get; set; }
    public string EntityName { get; set; }
    public long EntityId { get; set; }
    /// <summary>Global template of project/invoice rows; <c>null</c> for appointment rows (see <see cref="TemplateKey"/>).</summary>
    public long? TemplateId { get; set; }
    public NotificationTemplate Template { get; set; }
    /// <summary>Message kind of an appointment row (e.g. <c>ScheduleTimeChanged</c>); <c>null</c> for other rows.</summary>
    public string TemplateKey { get; set; }
    /// <summary>
    /// The preparation step (<see cref="Item"/>) whose customer SMS this is; <c>null</c> for every other row. Not a foreign key:
    /// a queue row must not keep a step from being deleted.
    /// </summary>
    public long? StepId { get; set; }
    /// <summary>
    /// The SMS action (<see cref="Flows.FlowAction"/>) of the flow this row belongs to. The row's entity is the
    /// <see cref="Flows.FlowRun"/>, or the project in rows older than the flows. Not a foreign key, like <see cref="StepId"/>.
    /// </summary>
    public long? FlowActionId { get; set; }
    public string CustomTemplateText { get; set; }
    public DateTime SendAt { get; set; }
    public DateTime? SentAt { get; set; }
    public long? PersonId { get; set; }

    /// <summary>Failed processing attempts of the SMS worker (INFRA-01); the row is cancelled after the last one.</summary>
    public int FailCount { get; set; }
    /// <summary>Last processing error (internal; never shown to customers).</summary>
    public string LastError { get; set; }

    public bool Canceled { get; set; }
    public long? CanceledById { get; set; }
    public User CanceledBy { get; set; }
    public DateTime? CanceledTime { get; set; }
    public string CancelDesc { get; set; }

    /// <summary>When a reminder for an event at <paramref name="eventTime"/> is sent: <paramref name="hoursBefore"/> earlier (APP-202).</summary>
    public static DateTime ReminderTime(DateTime eventTime, int hoursBefore) => eventTime.AddHours(-hoursBefore);

    /// <summary>
    /// Moves the reminder to the event's new time (APP-202). A cancelled reminder stays cancelled; a reminder already
    /// sent for the old time is sent again for the new one.
    /// </summary>
    public void Reschedule(DateTime eventTime, int hoursBefore)
    {
        if (Canceled)
            return;
        SendAt = ReminderTime(eventTime, hoursBefore);
        SentAt = null;
    }

    /// <summary>Makes a pending row due now so the SMS worker picks it up on its next run.</summary>
    public void SendNow(DateTime now) => SendAt = now;

    public void SetCancel(long canceledById)
    {
        Canceled = true;
        CanceledById = canceledById;
        CanceledTime = DateTime.Now;
    }
}