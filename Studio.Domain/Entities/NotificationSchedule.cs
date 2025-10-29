namespace Studio.Domain.Entities;

public class NotificationSchedule : BaseEntity
{
    public NotificationSchedule(string entityName, long entityId, DateTime sendAt)
    {
        EntityName = entityName;
        EntityId = entityId;
        SendAt = sendAt;
        SentAt = null;
    }

    public string EntityName { get; set; }
    public long EntityId { get; set; }
    public DateTime SendAt { get; set; }
    public DateTime? SentAt { get; set; }
}