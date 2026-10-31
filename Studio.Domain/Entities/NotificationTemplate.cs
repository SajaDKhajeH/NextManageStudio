namespace Studio.Domain.Entities;

public class NotificationTemplate : BaseEntity
{
    public string Title { get; set; }
    public string TemplateText { get; set; }
    public string DescForUser { get; set; }
    public string Keywords { get; set; }
    public string Key { get; set; }

    ///// <summary>
    ///// اگر مقدار داشته باشد این قالب فقط برای این نوع پروژه استفاده می شود؛
    ///// در غیر این صورت قالب سراسری (پیش‌فرض) است
    ///// </summary>
    //public long? ProjectTypeId { get; set; }
    //public Item ProjectType { get; set; }
    public bool SendToMother { get; set; }
    public bool SendToFather { get; set; }
    public int SendDaysToEvent { get; set; }
    public int SendHoursToEvent { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
    /// <summary>
    /// برای مواردی مثل علت لغو نوبت که قراره کاربر تمپلت بسازه از این فیلد میفهمیم این ردیف اونی هست که خودمون اول زدیم
    /// </summary>
    public bool IsBaseTemplate { get; set; }
    public bool SendSms { get; set; }
    public bool SendEmail { get; set; }
    public ICollection<User> Users { get; set; }
}
