namespace Studio.Domain.Entities;

public class Item : BaseEntity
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
    public long? NotificationTemplateId { get; set; }
    public NotificationTemplate NotificationTemplate { get; set; }
    /// <summary>
    /// ارسال پیامک بازگشت به مرحله قبل
    /// پیامک قوانین پروژه برای وقتی آیتم نوع پروژه هست
    /// </summary>
    public long? PreStepNotificationTemplateId { get; set; }
    /// <summary>
    /// ارسال پیامک بازگشت به مرحله قبل
    /// پیامک قوانین پروژه برای وقتی آیتم نوع پروژه هست
    /// </summary>
    public NotificationTemplate PreStepNotificationTemplate { get; set; }
    /// <summary>
    /// برای وقتی آیتم نوع پروژه هست. اینجا متن قوانین را میزنیم
    /// </summary>
    public string Desc { get; set; }
}
