namespace Studio.Domain.Entities;

public class Item : BaseEntity<Guid>
{
    public Item() { }
    public Item(string title)
    {
        Title = title;
    }
    public Category Category { get; set; }
    public short CategoryId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public short Priority { get; set; }
    public string Color { get; set; }
    public ICollection<Item> SubItems { get; set; }
    public Guid? NotificationTemplateId { get; set; }
    public NotificationTemplate NotificationTemplate { get; set; }
    /// <summary>
    /// ارسال پیامک بازگشت به مرحله قبل
    /// </summary>
    public Guid? PreStepNotificationTemplateId { get; set; }
    public NotificationTemplate PreStepNotificationTemplate { get; set; }
}
