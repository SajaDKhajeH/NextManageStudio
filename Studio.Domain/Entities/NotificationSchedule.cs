namespace Studio.Domain.Entities;

public class NotificationSchedule : BaseEntity
{
    public NotificationSchedule(string entityName, long entityId, DateTime sendAt, long templateId)
    {
        EntityName = entityName;
        EntityId = entityId;
        SendAt = sendAt;
        SentAt = null;
        TemplateId = templateId;
    }

    public string EntityName { get; set; }
    public long EntityId { get; set; }
    public long TemplateId { get; set; }
    public NotificationTemplate Template { get; set; }
    public DateTime SendAt { get; set; }
    public DateTime? SentAt { get; set; }
    
    public bool Canceled { get; set; }
    public long? CanceledById { get; set; }
    public User CanceledBy { get; set; }
    public DateTime? CanceledTime { get; set; }
}