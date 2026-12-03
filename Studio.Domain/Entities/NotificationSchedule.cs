namespace Studio.Domain.Entities;

public class NotificationSchedule : BaseEntity
{
    public NotificationSchedule(string entityName, long entityId, DateTime sendAt, long templateId, string customTemplateText = null)
    {
        EntityName = entityName;
        EntityId = entityId;
        SendAt = sendAt;
        SentAt = null;
        TemplateId = templateId;
        CustomTemplateText = customTemplateText;
    }

    /// <summary>Stable identity of a staged change; null for legacy queue rows.</summary>
    public Guid? OperationId { get; set; }
    public string EntityName { get; set; }
    public long EntityId { get; set; }
    public long TemplateId { get; set; }
    public NotificationTemplate Template { get; set; }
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