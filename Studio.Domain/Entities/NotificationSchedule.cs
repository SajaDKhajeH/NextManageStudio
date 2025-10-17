namespace Studio.Domain.Entities;

public class NotificationSchedule : BaseEntity
{
    public NotificationSchedule(string entityName, long entityId, DateTimeOffset sendAt)
    {
        EntityName = entityName;
        EntityId = entityId;
        SendAt = sendAt;
        SentAt = null;
    }

    public string EntityName { get; set; }
    public long EntityId { get; set; }
    public DateTimeOffset SendAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}