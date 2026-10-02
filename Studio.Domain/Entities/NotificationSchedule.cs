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

    public string EntityName { get; set; }
    public long EntityId { get; set; }
    public long TemplateId { get; set; }
    public NotificationTemplate Template { get; set; }
    public string CustomTemplateText { get; set; }
    public DateTime SendAt { get; set; }
    public DateTime? SentAt { get; set; }
    public long? PersonId { get; set; }

    public bool Canceled { get; set; }
    public long? CanceledById { get; set; }
    public User CanceledBy { get; set; }
    public DateTime? CanceledTime { get; set; }
    public string CancelDesc { get; set; }

    public void SetCancel(long canceledById)
    {
        Canceled = true;
        CanceledById = canceledById;
        CanceledTime = DateTime.Now;
    }
}